namespace ArchitectureBootstrap.Tests;

public sealed class EvidenceGraphTests
{
    [Fact]
    public void Converts_cross_unit_references_with_deterministic_ids()
    {
        var source = Graph();
        var first = EvidenceGraph.Convert(source);
        var reordered = source with
        {
            BuildUnits = source.BuildUnits.Reverse().ToArray(),
            Modules = source.Modules.Reverse().ToArray(),
            Symbols = source.Symbols.Reverse().ToArray()
        };
        var second = EvidenceGraph.Convert(reordered);

        Assert.Equal(EvidenceValidator.Serialize(first), EvidenceValidator.Serialize(second));
        var dependency = Assert.Single(first.Dependencies);
        Assert.Contains(first.Symbols, symbol => symbol.Id == dependency.SourceId);
        Assert.Contains(first.Symbols, symbol => symbol.Id == dependency.TargetId);
        Assert.Equal("complete", first.Completeness);
    }

    [Fact]
    public void Missing_target_is_explicitly_unresolved_and_marks_bundle_partial()
    {
        var source = Graph();
        var dependency = source.Dependencies[0] with
        {
            Target = new(GraphEntityKind.Symbol, "missing")
        };

        var bundle = EvidenceGraph.Convert(source with { Dependencies = [dependency] });

        Assert.Equal("partial", bundle.Completeness);
        var result = Assert.Single(bundle.Dependencies);
        Assert.Null(result.TargetId);
        Assert.Contains("missing", result.UnresolvedTarget!.Description);
        Assert.NotEmpty(bundle.Omissions);
        Assert.Empty(EvidenceValidator.Validate(bundle));
    }

    [Fact]
    public void Artifacts_and_modules_retain_their_build_unit_ownership()
    {
        var source = Graph();
        var artifact = new GraphArtifact("artifact-a", "Output", new(GraphEntityKind.BuildUnit, "unit-a"),
            [new("src/A.cs", 1)]);
        var module = source.Modules[0] with { Owner = new(GraphEntityKind.Artifact, artifact.Key) };

        var bundle = EvidenceGraph.Convert(source with
        {
            Artifacts = [artifact],
            Modules = [module, source.Modules[1]]
        });

        var output = Assert.Single(bundle.Artifacts);
        Assert.Contains(bundle.BuildUnits, unit => unit.Id == output.BuildUnitId);
        Assert.Contains(bundle.Modules, item => item.OwnerId == output.Id);
        Assert.Empty(EvidenceValidator.Validate(bundle));
    }

    [Fact]
    public void Rejects_failed_analysis_and_duplicate_logical_keys()
    {
        var graph = Graph();
        Assert.Throws<InvalidDataException>(() =>
            EvidenceGraph.Convert(graph with { Failed = true }));
        Assert.Throws<InvalidDataException>(() =>
            EvidenceGraph.Convert(graph with { BuildUnits = [graph.BuildUnits[0], graph.BuildUnits[0]] }));
    }

    [Fact]
    public void Rejects_partial_analysis_without_explanation_and_dangling_owners()
    {
        var graph = Graph();
        Assert.Throws<InvalidDataException>(() =>
            EvidenceGraph.Convert(graph with { Complete = false }));
        var orphan = graph.Symbols[0] with { Owner = new(GraphEntityKind.Module, "unknown") };
        Assert.Throws<InvalidDataException>(() =>
            EvidenceGraph.Convert(graph with { Symbols = [orphan] }));
    }

    private static GraphInput Graph() => EvidenceConformanceTests.MultiUnitGraph();
}
