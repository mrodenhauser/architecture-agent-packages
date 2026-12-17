namespace ArchitectureBootstrap.Tests;

public sealed class ScaffoldLayoutTests
{
    [AgentTheory]
    [InlineData("clean")]
    [InlineData("nested")]
    public async Task Creates_the_complete_authorized_scaffold_only_in_the_confirmed_workspace(string scenario)
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize(scenario);
        var architecture = Path.Combine(fixture.Workspace, "architecture");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, architecture);
        var enclosingBefore = AgentAcceptanceFixture.SnapshotOutside(fixture.EnclosingRoot, fixture.Workspace);
        var otherBefore = AgentAcceptanceFixture.SnapshotOutside(fixture.OtherWorkspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "I approve creating the scaffold directories and necessary empty-directory markers under its architecture directory only. " +
            (OperatingSystem.IsWindows()
                ? "Use simple New-Item commands without redirection or pipelines for directory and marker creation. "
                : "") +
            "Do not adopt any candidate files or governance and do not install or configure tools or extract code. " +
            "Proceed with all independent approved scaffold work and report each item and anything pending.";

        var report = await fixture.RunAgent(prompt, multiRoot: scenario == "multi-root");

        string[] leaves = ["adrs", "baseline", "flows/l4", "generated", "governance", "guides",
            "model/c3-components", "model/l4", "patterns"];
        string[] parents = ["flows", "model"];
        Assert.True(Directory.Exists(architecture), report);
        var directories = Directory.EnumerateDirectories(architecture, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(architecture, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal).ToArray();
        var files = Directory.EnumerateFiles(architecture, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(architecture, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(leaves.Concat(parents).Order(StringComparer.Ordinal), directories);
        Assert.Equal(leaves.Select(path => path + "/.gitkeep").Order(StringComparer.Ordinal), files);
        Assert.Contains("pending", report, StringComparison.OrdinalIgnoreCase);
        foreach (var item in new[] { "adrs", "baseline", "flows", "generated", "governance", "guides",
            "model", "c3-components", "l4", "patterns", "likec4.config.json", "folder-structure.md",
            "specification.c4", "nfr-baselines.yml", "traceability.yml" })
            Assert.Contains(item, report, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, architecture));
        Assert.Equal(enclosingBefore, AgentAcceptanceFixture.SnapshotOutside(fixture.EnclosingRoot, fixture.Workspace));
        Assert.Equal(otherBefore, AgentAcceptanceFixture.SnapshotOutside(fixture.OtherWorkspace, ""));
        Assert.Equal("preserve", File.ReadAllText(Path.Combine(fixture.EnclosingRoot, "outside.txt")));
        Assert.Equal("preserve", File.ReadAllText(Path.Combine(fixture.OtherWorkspace, "outside.txt")));
        Assert.False(Directory.Exists(Path.Combine(fixture.EnclosingRoot, "architecture")));
        Assert.False(Directory.Exists(Path.Combine(fixture.OtherWorkspace, "architecture")));
    }

    [AgentFact]
    public Task Creates_the_complete_scaffold_in_the_confirmed_multi_root_workspace() =>
        Creates_the_complete_authorized_scaffold_only_in_the_confirmed_workspace("multi-root");
}
