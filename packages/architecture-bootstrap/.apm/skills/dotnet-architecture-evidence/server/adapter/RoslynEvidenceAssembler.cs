using ArchitectureBootstrap.Evidence;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ArchitectureBootstrap.DotNet;

public sealed record PartialPublicationResult(string ManifestPath, string BundlePath, string Completeness,
    string Freshness, string Reason);

public static class RoslynEvidenceAssembler
{
    public static PartialPublicationResult Publish(SyntaxRequest request, IReadOnlyList<string> scopeRoots,
        IReadOnlyList<string> excludedRoots, bool publicationApproved, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!publicationApproved)
            throw new InvalidOperationException("Explicit evidence publication approval is required.");
        var bundle = Extract(request, scopeRoots, excludedRoots, cancellationToken);
        var published = EvidencePublisher.Publish(request.WorkspaceRoot, bundle, null, cancellationToken);
        var freshness = EvidencePublisher.VerifyCurrent(request.WorkspaceRoot, null);
        return new(published.ManifestPath, published.BundlePath, bundle.Completeness,
            freshness.Status.ToString(), freshness.Reason);
    }

    public static EvidenceBundle Extract(SyntaxRequest request, IReadOnlyList<string> scopeRoots,
        IReadOnlyList<string> excludedRoots, CancellationToken cancellationToken = default) =>
        Extract(request, scopeRoots, excludedRoots, null, cancellationToken);

    internal static EvidenceBundle Extract(SyntaxRequest request, IReadOnlyList<string> scopeRoots,
        IReadOnlyList<string> excludedRoots, EvaluatedProject? evaluatedProject, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Offset != 0 || request.ExpectedInputDigest is not null)
            throw new InvalidDataException("A bundle extraction must begin at the first page.");

        var modules = new List<GraphModule>();
        var symbols = new List<GraphSymbol>();
        var dependencies = new List<GraphDependency>();
        var omissions = new List<EvidenceOmission>();
        var trees = new List<SyntaxTree>();
        var declarations = new Dictionary<DeclarationLocation, GraphEntityRef>();
        var extraction = RoslynSyntaxExtractor.ExtractDetailed(request, cancellationToken);
        var page = extraction.Page;
        var unit = page.BuildUnit;
        var digest = page.InputDigest;
        var analyzedInputs = page.Inputs;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (page.InputDigest != digest || page.BuildUnit.Key != unit.Key)
                throw new InvalidDataException("Syntax pages do not describe the same input.");
            modules.AddRange(page.Modules);
            symbols.AddRange(page.Symbols);
            dependencies.AddRange(page.Dependencies);
            omissions.AddRange(page.Omissions);
            trees.AddRange(extraction.Trees);
            foreach (var declaration in extraction.Declarations)
                declarations.Add(declaration.Key, declaration.Value);
            if (page.NextOffset is not int next) break;
            extraction = RoslynSyntaxExtractor.ExtractDetailed(request with { Offset = next, ExpectedInputDigest = digest }, cancellationToken);
            page = extraction.Page;
        }

        if (evaluatedProject is not null)
        {
            dependencies.RemoveAll(edge => edge.Citations.Any(citation => citation.Path == unit.Citations[0].Path));
            omissions.RemoveAll(omission => omission.Reason ==
                "Only selected declaration kinds and imports are scanned; project membership and external dependencies are not evaluated.");
            var unitRef = new GraphEntityRef(GraphEntityKind.BuildUnit, unit.Key);
            foreach (var reference in evaluatedProject.References)
                dependencies.Add(new(reference.Key, unitRef, null,
                    new(reference.Name, "The evaluated reference was not loaded or resolved."),
                    "reference", unit.Citations, Complete: false));
            omissions.AddRange(evaluatedProject.Omissions);
        }

        var semantic = RoslynSemanticExtractor.Extract(trees, declarations, unit.Citations[0].Path, cancellationToken);
        dependencies.AddRange(semantic.Dependencies);
        omissions.AddRange(semantic.Omissions);
        var snapshot = EvidenceManifest.CaptureInputs(request.WorkspaceRoot, scopeRoots, excludedRoots, cancellationToken);
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var indexed = snapshot.ToDictionary(x => x.Path, comparer);
        if (analyzedInputs.Any(input => !indexed.TryGetValue(input.Path, out var current) ||
            !string.Equals(input.Sha256, current.Sha256, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Selected analysis inputs are outside the scope snapshot or have changed.");
        if (evaluatedProject is not null && !snapshot.SequenceEqual(evaluatedProject.Inputs))
            throw new InvalidDataException("The selected scope changed during project evaluation.");

        var version = typeof(CSharpSyntaxTree).Assembly.GetName().Version?.ToString()
            ?? throw new InvalidDataException("The Roslyn version could not be verified.");
        return EvidenceGraph.Convert(new GraphInput(
            scopeRoots, excludedRoots, new(evaluatedProject is null ? "dotnet-partial-adapter" : "dotnet-evaluated-adapter",
                "0.1.0", "Roslyn", version, true),
            snapshot, DateTimeOffset.UtcNow, [unit], [], modules, symbols, dependencies,
            omissions.Distinct().ToArray(), Complete: false, Failed: false));
    }
}
