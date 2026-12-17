using System.Security.Cryptography;
using System.Text;

namespace ArchitectureBootstrap.Evidence;

public enum GraphEntityKind { BuildUnit, Artifact, Module, Symbol }
public sealed record GraphEntityRef(GraphEntityKind Kind, string Key);
public sealed record GraphBuildUnit(string Key, string Name, IReadOnlyList<EvidenceCitation> Citations);
public sealed record GraphArtifact(string Key, string Name, GraphEntityRef BuildUnit, IReadOnlyList<EvidenceCitation> Citations);
public sealed record GraphModule(string Key, string Name, GraphEntityRef Owner, IReadOnlyList<EvidenceCitation> Citations);
public sealed record GraphSymbol(string Key, string Name, string Kind, GraphEntityRef Owner, IReadOnlyList<EvidenceCitation> Citations);
public sealed record GraphDependency(string Key, GraphEntityRef Source, GraphEntityRef? Target,
    EvidenceUnresolvedTarget? UnresolvedTarget, string Kind, IReadOnlyList<EvidenceCitation> Citations, bool Complete = true);
public sealed record GraphInput(
    IReadOnlyList<string> IncludedRoots,
    IReadOnlyList<string> ExcludedRoots,
    EvidenceProducer Producer,
    IReadOnlyList<EvidenceInput> Inputs,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<GraphBuildUnit> BuildUnits,
    IReadOnlyList<GraphArtifact> Artifacts,
    IReadOnlyList<GraphModule> Modules,
    IReadOnlyList<GraphSymbol> Symbols,
    IReadOnlyList<GraphDependency> Dependencies,
    IReadOnlyList<EvidenceOmission> Omissions,
    bool Complete,
    bool Failed);

public static class EvidenceGraph
{
    public static EvidenceBundle Convert(GraphInput graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (graph.Failed) throw new InvalidDataException("Failed analysis cannot produce an evidence bundle.");
        var ids = new Dictionary<GraphEntityRef, string>();
        void Register(GraphEntityKind kind, string key)
        {
            if (string.IsNullOrWhiteSpace(key) || !Enum.IsDefined(kind))
                throw new InvalidDataException("An entity has an invalid stable key or kind.");
            var reference = new GraphEntityRef(kind, key);
            if (!ids.TryAdd(reference, Id(kind.ToString(), key)))
                throw new InvalidDataException($"Duplicate {kind} key: {key}");
        }

        foreach (var item in graph.BuildUnits) Register(GraphEntityKind.BuildUnit, item.Key);
        foreach (var item in graph.Artifacts) Register(GraphEntityKind.Artifact, item.Key);
        foreach (var item in graph.Modules) Register(GraphEntityKind.Module, item.Key);
        foreach (var item in graph.Symbols) Register(GraphEntityKind.Symbol, item.Key);

        string Resolve(GraphEntityRef reference)
        {
            if (reference is null || !ids.TryGetValue(reference, out var id))
                throw new InvalidDataException($"Unknown entity reference: {reference}");
            return id;
        }

        var units = graph.BuildUnits.Select(x => new EvidenceBuildUnit(
            Resolve(new(GraphEntityKind.BuildUnit, x.Key)), x.Name, Citations(x.Citations))).OrderBy(x => x.Id, StringComparer.Ordinal).ToArray();
        var artifacts = graph.Artifacts.Select(x => new EvidenceArtifact(
            Resolve(new(GraphEntityKind.Artifact, x.Key)), x.Name, Resolve(x.BuildUnit),
            Citations(x.Citations))).OrderBy(x => x.Id, StringComparer.Ordinal).ToArray();
        var modules = graph.Modules.Select(x => new EvidenceModule(
            Resolve(new(GraphEntityKind.Module, x.Key)), x.Name, Resolve(x.Owner),
            Citations(x.Citations))).OrderBy(x => x.Id, StringComparer.Ordinal).ToArray();
        var symbols = graph.Symbols.Select(x =>
        {
            if (!EvidenceValidator.IsSymbolKind(x.Kind)) throw new InvalidDataException($"Unsupported symbol kind: {x.Kind}");
            return new EvidenceSymbol(Resolve(new(GraphEntityKind.Symbol, x.Key)), x.Name, x.Kind,
                Resolve(x.Owner), Citations(x.Citations));
        }).OrderBy(x => x.Id, StringComparer.Ordinal).ToArray();

        var omissions = graph.Omissions.ToList();
        var dependencyKeys = new HashSet<string>(StringComparer.Ordinal);
        var dependencies = new List<EvidenceDependency>();
        foreach (var dependency in graph.Dependencies)
        {
            if (string.IsNullOrWhiteSpace(dependency.Key) || !dependencyKeys.Add(dependency.Key))
                throw new InvalidDataException("Missing or duplicate dependency key.");
            if (!EvidenceValidator.IsDependencyKind(dependency.Kind))
                throw new InvalidDataException($"Unsupported dependency kind: {dependency.Kind}");
            if ((dependency.Target is null) == (dependency.UnresolvedTarget is null))
                throw new InvalidDataException("A dependency needs exactly one target or unresolved target.");
            var citations = Citations(dependency.Citations);
            if (citations.Count == 0) throw new InvalidDataException("A dependency needs a source citation.");
            string? targetId = null;
            var unresolved = dependency.UnresolvedTarget;
            if (dependency.Target is not null && !ids.TryGetValue(dependency.Target, out targetId))
                unresolved = new($"{dependency.Target.Kind}: {dependency.Target.Key}",
                    "Target was not present in the analyzed scope.");
            var partial = unresolved is not null || !dependency.Complete;
            if (partial)
                omissions.Add(new(citations[0].Path, unresolved?.Diagnostic ?? "Dependency analysis is incomplete."));
            dependencies.Add(new(Id("Dependency", dependency.Key), Resolve(dependency.Source), targetId,
                unresolved, dependency.Kind, citations, partial ? "partial" : "complete"));
        }

        if (!graph.Complete && omissions.Count == 0)
            throw new InvalidDataException("Partial analysis requires an explicit omission.");
        var bundle = new EvidenceBundle(
            "1.0.0",
            new(graph.IncludedRoots.ToArray(), graph.ExcludedRoots.ToArray(), units.Select(x => x.Id).ToArray()),
            graph.Producer,
            graph.Inputs.OrderBy(x => x.Path, StringComparer.Ordinal).ToArray(),
            graph.GeneratedAt,
            units, artifacts, modules, symbols,
            dependencies.OrderBy(x => x.Id, StringComparer.Ordinal).ToArray(),
            omissions.Distinct().OrderBy(x => x.Scope, StringComparer.Ordinal).ThenBy(x => x.Reason, StringComparer.Ordinal).ToArray(),
            graph.Complete && omissions.Count == 0 ? "complete" : "partial");
        var errors = EvidenceValidator.Validate(bundle);
        if (errors.Count != 0) throw new InvalidDataException(string.Join(" ", errors));
        return bundle;
    }

    private static string Id(string kind, string key)
    {
        var bytes = Encoding.UTF8.GetBytes($"{kind.Length}:{kind}{key.Length}:{key}");
        return $"{kind.ToLowerInvariant()}:{System.Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()}";
    }

    private static IReadOnlyList<EvidenceCitation> Citations(IReadOnlyList<EvidenceCitation> citations) =>
        citations.OrderBy(x => x.Path, StringComparer.Ordinal).ThenBy(x => x.Line).ToArray();
}
