using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using ArchitectureBootstrap.Evidence;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace ArchitectureBootstrap.DotNet;

public sealed record SyntaxRequest(
    string WorkspaceRoot,
    string ProjectPath,
    IReadOnlyList<string> SourcePaths,
    int Offset,
    int PageSize,
    string? ExpectedInputDigest,
    bool TrustedWorkspace,
    bool ExtractionApproved);

public sealed record SyntaxPage(
    string InputDigest,
    IReadOnlyList<EvidenceInput> Inputs,
    int? NextOffset,
    GraphBuildUnit BuildUnit,
    IReadOnlyList<GraphModule> Modules,
    IReadOnlyList<GraphSymbol> Symbols,
    IReadOnlyList<GraphDependency> Dependencies,
    IReadOnlyList<EvidenceOmission> Omissions);

internal sealed record DeclarationLocation(string Path, TextSpan Span, int RawKind);
internal sealed record SyntaxExtraction(
    SyntaxPage Page,
    IReadOnlyList<SyntaxTree> Trees,
    IReadOnlyDictionary<DeclarationLocation, GraphEntityRef> Declarations);

public static class RoslynSyntaxExtractor
{
    private const int MaxFiles = 100;
    private const int MaxPageSize = 25;
    private const long MaxInputBytes = 10 * 1024 * 1024;
    private const int MaxFactsPerPage = 5000;
    private const int MaxNodesPerPage = 200000;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static SyntaxPage Extract(SyntaxRequest request, CancellationToken cancellationToken = default) =>
        ExtractDetailed(request, cancellationToken).Page;

    internal static SyntaxExtraction ExtractDetailed(SyntaxRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        if (!request.TrustedWorkspace || !request.ExtractionApproved)
            throw new InvalidOperationException("A trusted workspace and explicit extraction approval are required.");
        if (request.SourcePaths is null || request.SourcePaths.Count is < 1 or > MaxFiles ||
            request.PageSize is < 1 or > MaxPageSize || request.Offset < 0 ||
            request.Offset >= request.SourcePaths.Count)
            throw new InvalidDataException("Invalid source count, page size, or offset.");
        if (request.Offset > 0 && string.IsNullOrWhiteSpace(request.ExpectedInputDigest))
            throw new InvalidDataException("Later pages require the digest returned by the first page.");
        if (!Path.IsPathFullyQualified(request.WorkspaceRoot))
            throw new InvalidDataException("Workspace root must be absolute.");
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(request.WorkspaceRoot));
        if ((File.GetAttributes(root) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
            throw new IOException("Workspace root is not a physical directory.");

        var comparison = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var project = Normalize(request.ProjectPath);
        if (!project.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The selected build unit must be a C# project file.");
        var sources = request.SourcePaths.Select(Normalize).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (sources.Distinct(comparison).Count() != sources.Length ||
            sources.Any(x => !x.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Source paths must be unique C# files.");

        var inputs = new Dictionary<string, byte[]>(comparison);
        long totalBytes = 0;
        foreach (var path in sources.Prepend(project))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var fullPath = Resolve(root, path);
            var length = new FileInfo(fullPath).Length;
            if (length < 0 || length > MaxInputBytes || totalBytes + length > MaxInputBytes)
                throw new InvalidDataException("Selected input exceeds the 10 MiB limit.");
            var bytes = ReadBounded(fullPath, MaxInputBytes - totalBytes, cancellationToken);
            totalBytes += bytes.LongLength;
            if (totalBytes > MaxInputBytes)
                throw new InvalidDataException("Selected input changed or exceeds the 10 MiB limit.");
            inputs.Add(path, bytes);
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> lengthBytes = stackalloc byte[8];
        foreach (var input in inputs.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var name = Encoding.UTF8.GetBytes(input.Key);
            BinaryPrimitives.WriteInt64BigEndian(lengthBytes, name.Length);
            hash.AppendData(lengthBytes);
            hash.AppendData(name);
            BinaryPrimitives.WriteInt64BigEndian(lengthBytes, input.Value.LongLength);
            hash.AppendData(lengthBytes);
            hash.AppendData(input.Value);
        }
        var digest = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        var inputDigests = inputs.OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new EvidenceInput(x.Key, Convert.ToHexString(SHA256.HashData(x.Value)).ToLowerInvariant()))
            .ToArray();
        if (request.ExpectedInputDigest is not null &&
            !string.Equals(request.ExpectedInputDigest, digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Selected inputs changed between pages.");

        var unitRef = new GraphEntityRef(GraphEntityKind.BuildUnit, "project:" + project);
        var unit = new GraphBuildUnit(unitRef.Key, project, [new(project, null)]);
        var modules = new List<GraphModule>();
        var symbols = new List<GraphSymbol>();
        var dependencies = new List<GraphDependency>();
        var omissions = new List<EvidenceOmission>
        {
            new(project, "Only selected declaration kinds and imports are scanned; project membership and external dependencies are not evaluated.")
        };
        var trees = new List<SyntaxTree>();
        var declarations = new Dictionary<DeclarationLocation, GraphEntityRef>();
        if (request.Offset == 0)
            ReadProjectReferences(project, inputs[project], unitRef, dependencies, omissions, cancellationToken);
        var scannedNodes = 0;
        var limitReached = false;
        foreach (var source in sources.Skip(request.Offset).Take(request.PageSize))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (limitReached)
            {
                omissions.Add(new(source, "Source was omitted because the page fact or syntax-node limit was reached."));
                continue;
            }
            var bytes = inputs[source];
            var offset = bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf ? 3 : 0;
            string text;
            try
            {
                text = Utf8.GetString(bytes, offset, bytes.Length - offset);
            }
            catch (DecoderFallbackException ex)
            {
                throw new InvalidDataException($"Source is not UTF-8: {source}", ex);
            }
            var tree = CSharpSyntaxTree.ParseText(text, path: source, cancellationToken: cancellationToken);
            trees.Add(tree);
            var syntax = tree.GetRoot(cancellationToken);
            var moduleRef = new GraphEntityRef(GraphEntityKind.Module, "source:" + source);
            modules.Add(new(moduleRef.Key, source, unitRef, [new(source, 1)]));
            var owners = new Dictionary<SyntaxNode, GraphEntityRef>();
            var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
            var omittedLongName = false;
            var omittedMissingName = false;
            foreach (var node in syntax.DescendantNodes())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (++scannedNodes > MaxNodesPerPage || symbols.Count + dependencies.Count >= MaxFactsPerPage)
                {
                    omissions.Add(new(source, "Syntax facts were truncated at the page limit."));
                    limitReached = true;
                    break;
                }
                if (node is UsingDirectiveSyntax import)
                {
                    var description = import.Name?.ToString();
                    if (string.IsNullOrWhiteSpace(description)) description = "(incomplete using directive)";
                    if (description.Length > 256) description = description[..256] + "...";
                    var importKey = UniqueKey(source, "using", Namespace(import), Tokens(import), occurrences);
                    dependencies.Add(new(importKey, unitRef, null,
                        new(description, "Syntax-only analysis cannot resolve this import."), "reference", [Citation(source, import)]));
                }
                var (name, kind) = Symbol(node);
                if (name is null) continue;
                if (string.IsNullOrWhiteSpace(name))
                {
                    if (!omittedMissingName)
                        omissions.Add(new(source, "Declarations without a valid name were omitted."));
                    omittedMissingName = true;
                    continue;
                }
                if (name.Length > 256)
                {
                    if (!omittedLongName)
                        omissions.Add(new(source, "Declarations with overlong names were omitted."));
                    omittedLongName = true;
                    continue;
                }
                var owner = node.Ancestors().Select(x => owners.GetValueOrDefault(x)).FirstOrDefault(x => x is not null) ?? moduleRef;
                var key = UniqueKey(source, node.RawKind.ToString(), Namespace(node),
                    $"{owner.Key.Length}:{owner.Key}{Signature(node, name)}", occurrences);
                var reference = new GraphEntityRef(GraphEntityKind.Symbol, key);
                owners.Add(node, reference);
                declarations.Add(new(source, node.Span, node.RawKind), reference);
                symbols.Add(new(key, name, kind!, owner, [Citation(source, node)]));
            }
            var parseErrors = tree.GetDiagnostics(cancellationToken)
                .Where(x => x.Severity == DiagnosticSeverity.Error).Take(101).ToArray();
            foreach (var error in parseErrors.Take(100))
            {
                var message = error.GetMessage();
                omissions.Add(new(source, $"{error.Id}: {(message.Length <= 512 ? message : message[..512] + "...")}"));
            }
            if (parseErrors.Length > 100)
                omissions.Add(new(source, "Additional syntax diagnostics were omitted after 100 errors."));
        }
        var next = request.Offset + request.PageSize;
        var page = new SyntaxPage(digest, inputDigests, next < sources.Length ? next : null,
            unit, modules, symbols, dependencies, omissions);
        return new(page, trees, declarations);
    }

    private static void ReadProjectReferences(string project, byte[] bytes, GraphEntityRef unit,
        List<GraphDependency> dependencies, List<EvidenceOmission> omissions, CancellationToken cancellationToken)
    {
        var candidates = new List<GraphDependency>();
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        var ancestors = new List<(string Name, bool Conditional, bool Native)>();
        string? projectNamespace = null;
        var skipped = false;
        var nodes = 0;
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxInputBytes
            });
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (++nodes > MaxNodesPerPage)
                {
                    omissions.Add(new(project, "Project XML was omitted because its node limit was reached."));
                    return;
                }
                if (reader.NodeType != XmlNodeType.Element) continue;
                while (ancestors.Count > reader.Depth) ancestors.RemoveAt(ancestors.Count - 1);
                if (reader.Depth == 0)
                {
                    if (reader.LocalName != "Project" ||
                        reader.NamespaceURI is not ("" or "http://schemas.microsoft.com/developer/msbuild/2003"))
                    {
                        omissions.Add(new(project, "Project XML has an unsupported root element or namespace."));
                        return;
                    }
                    projectNamespace = reader.NamespaceURI;
                }
                var conditional = ancestors.Any(item => item.Conditional) ||
                    !string.IsNullOrWhiteSpace(reader.GetAttribute("Condition")) ||
                    reader.LocalName is "Choose" or "When" or "Otherwise";
                if ((reader.LocalName is "ProjectReference" or "PackageReference") &&
                    reader.NamespaceURI == projectNamespace && ancestors.All(item => item.Native) &&
                    (reader.Depth != 2 || ancestors.Count != 2 || ancestors[1].Name != "ItemGroup"))
                    skipped = true;
                if (reader.Depth == 2 && ancestors.Count == 2 &&
                    ancestors[0].Name == "Project" && ancestors[1].Name == "ItemGroup" &&
                    ancestors.All(item => item.Native) && reader.NamespaceURI == projectNamespace &&
                    (reader.LocalName is "ProjectReference" or "PackageReference"))
                {
                    var include = reader.GetAttribute("Include");
                    if (conditional || string.IsNullOrWhiteSpace(include) || include.Length > 256 ||
                        include.IndexOfAny(['$', '@', '%', '*', '?', ';']) >= 0)
                    {
                        skipped = true;
                    }
                    else
                    {
                        if (candidates.Count >= MaxFactsPerPage)
                        {
                            omissions.Add(new(project, "Project references were omitted because the fact limit was reached."));
                            return;
                        }
                        var line = ((IXmlLineInfo)reader).HasLineInfo() ? ((IXmlLineInfo)reader).LineNumber : (int?)null;
                        var key = UniqueKey(project, reader.LocalName, "", include, occurrences);
                        candidates.Add(new(key, unit, null,
                            new(include, "Declared in project XML; MSBuild conditions and target resolution were not evaluated."),
                            "reference", [new(project, line)], Complete: false));
                    }
                }
                ancestors.Add((reader.LocalName, conditional, reader.NamespaceURI == projectNamespace));
            }
        }
        catch (XmlException ex)
        {
            var message = ex.Message.Length <= 512 ? ex.Message : ex.Message[..512] + "...";
            omissions.Add(new(project, $"Project XML could not be read: {message}"));
            return;
        }
        if (skipped)
            omissions.Add(new(project, "Conditional or nonliteral project references were omitted without evaluation."));
        dependencies.AddRange(candidates);
    }

    private static (string? Name, string? Kind) Symbol(SyntaxNode node) => node switch
    {
        BaseTypeDeclarationSyntax type => (type.Identifier.ValueText, "type"),
        DelegateDeclarationSyntax type => (type.Identifier.ValueText, "type"),
        MethodDeclarationSyntax method => (method.Identifier.ValueText, "callable"),
        ConstructorDeclarationSyntax constructor => (constructor.Identifier.ValueText, "callable"),
        LocalFunctionStatementSyntax local => (local.Identifier.ValueText, "callable"),
        PropertyDeclarationSyntax property => (property.Identifier.ValueText, "data"),
        EventDeclarationSyntax eventDeclaration => (eventDeclaration.Identifier.ValueText, "event"),
        VariableDeclaratorSyntax variable when variable.Parent?.Parent is FieldDeclarationSyntax =>
            (variable.Identifier.ValueText, "data"),
        VariableDeclaratorSyntax variable when variable.Parent?.Parent is EventFieldDeclarationSyntax =>
            (variable.Identifier.ValueText, "event"),
        _ => (null, null)
    };

    private static EvidenceCitation Citation(string path, SyntaxNode node) =>
        new(path, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1);

    private static string Namespace(SyntaxNode node) =>
        string.Join(".", node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
            .Reverse().Select(x => Tokens(x.Name)));

    private static string Signature(SyntaxNode node, string name) => node switch
    {
        MethodDeclarationSyntax method => $"{name.Length}:{name}{Tokens(method.TypeParameterList)}{Parameters(method.ParameterList)}",
        ConstructorDeclarationSyntax constructor => $"{name.Length}:{name}{Parameters(constructor.ParameterList)}",
        LocalFunctionStatementSyntax local => $"{name.Length}:{name}{Tokens(local.TypeParameterList)}{Parameters(local.ParameterList)}",
        TypeDeclarationSyntax type => $"{name.Length}:{name}{Tokens(type.TypeParameterList)}",
        DelegateDeclarationSyntax type => $"{name.Length}:{name}{Tokens(type.TypeParameterList)}{Parameters(type.ParameterList)}",
        _ => $"{name.Length}:{name}"
    };

    private static string Parameters(ParameterListSyntax list) =>
        string.Concat(list.Parameters.Select(parameter =>
        {
            var modifiers = string.Concat(parameter.Modifiers
                .Where(token => token.IsKind(SyntaxKind.RefKeyword) ||
                    token.IsKind(SyntaxKind.OutKeyword) || token.IsKind(SyntaxKind.InKeyword))
                .Select(token => $"{token.Text.Length}:{token.Text}"));
            var signature = modifiers + Tokens(parameter.Type);
            return $"{signature.Length}:{signature}";
        }));

    private static string Tokens(SyntaxNode? node) =>
        node is null ? "" : string.Concat(node.DescendantTokens().Select(token => $"{token.Text.Length}:{token.Text}"));

    private static string UniqueKey(string source, string kind, string scope, string signature,
        Dictionary<string, int> occurrences)
    {
        var value = $"{source.Length}:{source}{kind.Length}:{kind}{scope.Length}:{scope}{signature.Length}:{signature}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
        var index = occurrences.GetValueOrDefault(hash);
        occurrences[hash] = index + 1;
        return $"{hash}:{index}";
    }

    private static string Normalize(string path)
    {
        if (!EvidenceValidator.IsRelativePath(path))
            throw new InvalidDataException("Input path must be workspace-relative and must not escape.");
        return path.Replace('\\', '/');
    }

    private static string Resolve(string root, string relative)
    {
        var current = root;
        foreach (var segment in relative.Split('/'))
        {
            current = Path.Combine(current, segment);
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"Input contains a symbolic link or junction: {relative}");
        }
        if ((File.GetAttributes(current) & FileAttributes.Directory) != 0)
            throw new InvalidDataException($"Input is not a file: {relative}");
        return current;
    }

    private static byte[] ReadBounded(string path, long limit, CancellationToken cancellationToken)
    {
        using var stream = File.OpenRead(path);
        using var result = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) != 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (result.Length + read > limit)
                throw new InvalidDataException("Selected input changed or exceeds the 10 MiB limit.");
            result.Write(buffer, 0, read);
        }
        return result.ToArray();
    }
}
