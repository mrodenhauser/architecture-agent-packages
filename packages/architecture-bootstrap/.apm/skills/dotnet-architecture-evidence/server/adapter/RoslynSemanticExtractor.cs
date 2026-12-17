using System.Security.Cryptography;
using System.Text;
using ArchitectureBootstrap.Evidence;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchitectureBootstrap.DotNet;

internal sealed record SemanticExtraction(IReadOnlyList<GraphDependency> Dependencies, IReadOnlyList<EvidenceOmission> Omissions);

internal static class RoslynSemanticExtractor
{
    private const int MaxNames = 20000;
    private const int MaxEdges = 5000;

    public static SemanticExtraction Extract(IReadOnlyList<SyntaxTree> trees,
        IReadOnlyDictionary<DeclarationLocation, GraphEntityRef> declarations, string scope, CancellationToken cancellationToken)
    {
        var compilation = CSharpCompilation.Create("ArchitectureEvidence",
            syntaxTrees: trees, options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var dependencies = new List<GraphDependency>();
        var omissions = new List<EvidenceOmission>
        {
            new(scope, "Semantic references are conditional on an isolated compilation without project configuration or external references; actual build bindings are not verified.")
        };
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        var visitedNames = 0;
        foreach (var tree in trees)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var model = compilation.GetSemanticModel(tree);
            foreach (var node in tree.GetRoot(cancellationToken).DescendantNodes().OfType<IdentifierNameSyntax>())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (++visitedNames > MaxNames || dependencies.Count >= MaxEdges)
                {
                    omissions.Add(new(tree.FilePath, "Semantic references were truncated at the analysis limit."));
                    return new(dependencies, omissions);
                }
                if (node.Ancestors().OfType<UsingDirectiveSyntax>().Any()) continue;
                var target = model.GetSymbolInfo(node, cancellationToken).Symbol?.OriginalDefinition;
                if (target is null) continue;
                var source = node.Ancestors()
                    .Select(ancestor => declarations.GetValueOrDefault(new(tree.FilePath, ancestor.Span, ancestor.RawKind)))
                    .FirstOrDefault(reference => reference is not null)
                    ?? new GraphEntityRef(GraphEntityKind.Module, "source:" + tree.FilePath);
                var targets = new HashSet<GraphEntityRef>();
                foreach (var syntaxReference in target.DeclaringSyntaxReferences)
                {
                    var targetNode = syntaxReference.GetSyntax(cancellationToken);
                    var location = new DeclarationLocation(syntaxReference.SyntaxTree.FilePath, targetNode.Span, targetNode.RawKind);
                    if (declarations.TryGetValue(location, out var reference)) targets.Add(reference);
                }
                foreach (var targetReference in targets.OrderBy(x => x.Key, StringComparer.Ordinal))
                {
                    if (dependencies.Count >= MaxEdges)
                    {
                        omissions.Add(new(tree.FilePath, "Semantic references were truncated at the analysis limit."));
                        return new(dependencies, omissions);
                    }
                    var rawKey = $"{tree.FilePath.Length}:{tree.FilePath}{source.Key.Length}:{source.Key}" +
                        $"{targetReference.Key.Length}:{targetReference.Key}{node.Identifier.ValueText.Length}:{node.Identifier.ValueText}";
                    var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey))).ToLowerInvariant();
                    var occurrence = occurrences.GetValueOrDefault(hash);
                    occurrences[hash] = occurrence + 1;
                    var citation = new EvidenceCitation(tree.FilePath, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                    dependencies.Add(new($"semantic:{hash}:{occurrence}", source, targetReference, null,
                        "reference", [citation], Complete: false));
                }
            }
        }
        return new(dependencies, omissions);
    }
}
