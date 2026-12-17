namespace ArchitectureBootstrap.Tests;

public sealed class EvidenceConformanceTests
{
    [Fact]
    public void Valid_bundle_has_no_validation_errors()
    {
        Assert.Empty(EvidenceValidator.Validate(ValidBundle()));
    }

    [Fact]
    public void Serialization_round_trips_valid_neutral_evidence()
    {
        var bundle = ValidBundle();
        var restored = EvidenceValidator.Deserialize(EvidenceValidator.Serialize(bundle));
        Assert.Equal(bundle.BuildUnits[0].Id, restored.BuildUnits[0].Id);
        Assert.Equal(bundle.Scope.IncludedRoots, restored.Scope.IncludedRoots);
    }

    [Fact]
    public void Rejects_unsupported_versions_escaping_paths_and_dangling_references()
    {
        var bundle = ValidBundle() with
        {
            SchemaVersion = "2.0.0",
            Inputs = [new("../outside.cs", new string('a', 64))],
            Dependencies = [new("d1", "missing", "u1", null, "reference", [new("source.cs", 1)], "complete")]
        };

        var errors = EvidenceValidator.Validate(bundle);

        Assert.Contains(errors, error => error.Contains("schemaVersion"));
        Assert.Contains(errors, error => error.Contains("inputs"));
        Assert.Contains(errors, error => error.Contains("sourceId"));
    }

    [Fact]
    public void Rejects_duplicate_ids_and_unresolved_complete_evidence()
    {
        var bundle = ValidBundle() with
        {
            Modules = [new("u1", "Example", "u1", [new("source.cs", 1)])],
            Dependencies = [new("d1", "u1", null, new("external", "not resolved"), "reference", [new("source.cs", 1)], "partial")]
        };

        var errors = EvidenceValidator.Validate(bundle);

        Assert.Contains(errors, error => error.Contains("duplicate"));
        Assert.Contains(errors, error => error.Contains("complete", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Rejects_a_complete_unresolved_dependency_in_partial_evidence()
    {
        var bundle = ValidBundle() with
        {
            Completeness = "partial",
            Omissions = [new("source.cs", "External target was not resolved.")],
            Dependencies = [new("d1", "u1", null, new("external", "not resolved"),
                "reference", [new("source.cs", 1)], "complete")]
        };

        Assert.Contains(EvidenceValidator.Validate(bundle), error => error.Contains("unresolved dependency"));
    }

    [Fact]
    public void Reports_null_collection_records_instead_of_trusting_them()
    {
        var bundle = ValidBundle() with { Modules = [null!] };
        Assert.Contains(EvidenceValidator.Validate(bundle), error => error.Contains("null record"));
    }

    [Fact]
    public void Rejects_inputs_outside_scope_and_uncaptured_citations()
    {
        var bundle = ValidBundle() with
        {
            Scope = new(["src"], [], ["u1"]),
            Inputs = [new("outside.cs", new string('a', 64))],
            BuildUnits = [new("u1", "Unit", [new("src/uncaptured.cs", 1)])]
        };

        var errors = EvidenceValidator.Validate(bundle);

        Assert.Contains(errors, error => error.Contains("scope"));
        Assert.Contains(errors, error => error.Contains("citations"));
    }

    [Fact]
    public void Rejects_unknown_version_one_kind_values()
    {
        var bundle = ValidBundle() with
        {
            Symbols = [new("s1", "Example", "unknown-kind", "u1", [new("source.cs", 1)])],
            Dependencies = [new("d1", "u1", "s1", null, "unknown-kind", [new("source.cs", 1)], "complete")]
        };

        var errors = EvidenceValidator.Validate(bundle);

        Assert.Contains(errors, error => error.Contains("symbol kind"));
        Assert.Contains(errors, error => error.Contains("dependency kind"));
    }

    [Fact]
    public void Rejects_unsafe_platform_paths()
    {
        Assert.False(EvidenceValidator.IsRelativePath("src/file\0.cs"));
        if (OperatingSystem.IsWindows())
        {
            Assert.False(EvidenceValidator.IsRelativePath("src/.. /outside.cs"));
            Assert.False(EvidenceValidator.IsRelativePath("src/NUL.cs"));
            Assert.False(EvidenceValidator.IsRelativePath("src/NUL .cs"));
            Assert.False(EvidenceValidator.IsRelativePath("src/a?.cs"));
            Assert.True(EvidenceValidator.IsRelativePath("src/ordinary.cs"));
        }
    }

    [Fact]
    public void Shared_graph_fixture_preserves_cross_unit_edges_and_partial_scope()
    {
        var fixture = MultiUnitGraph();
        var result = EvidenceGraph.Convert(fixture with
        {
            ExcludedRoots = ["src/omitted"],
            Complete = false,
            Omissions = [new("src/omitted", "This scope was not analyzed.")]
        });

        Assert.Equal("partial", result.Completeness);
        Assert.Equal(2, result.BuildUnits.Count);
        Assert.Equal(2, result.Modules.Count);
        Assert.Single(result.Dependencies);
        Assert.Equal(["src/omitted"], result.Scope.ExcludedRoots);
        Assert.Empty(EvidenceValidator.Validate(result));
    }

    internal static GraphInput MultiUnitGraph()
    {
        EvidenceCitation[] first = [new("src/A.cs", 1)];
        EvidenceCitation[] second = [new("src/B.cs", 1)];
        return new(
            ["src"], [], new("adapter", "1.0.0", "analyzer", "1.0.0", true),
            [new("src/A.cs", new string('a', 64)), new("src/B.cs", new string('b', 64))],
            new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero),
            [new("unit-a", "A", first), new("unit-b", "B", second)],
            [],
            [new("module-a", "A", new(GraphEntityKind.BuildUnit, "unit-a"), first),
             new("module-b", "B", new(GraphEntityKind.BuildUnit, "unit-b"), second)],
            [new("symbol-a", "A", "type", new(GraphEntityKind.Module, "module-a"), first),
             new("symbol-b", "B", "type", new(GraphEntityKind.Module, "module-b"), second)],
            [new("dependency-a-b", new(GraphEntityKind.Symbol, "symbol-a"),
                new(GraphEntityKind.Symbol, "symbol-b"), null, "reference", first)],
            [], true, false);
    }

    internal static EvidenceBundle ValidBundle() => new(
        "1.0.0",
        new(["."], [], ["u1"]),
        new("adapter", "1.0.0", "analyzer", "1.0.0", true),
        [new("source.cs", new string('a', 64))],
        new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero),
        [new("u1", "Unit", [new("source.cs", 1)])],
        [], [], [], [], [], "complete");
}
