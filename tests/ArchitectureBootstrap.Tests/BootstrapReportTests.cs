namespace ArchitectureBootstrap.Tests;

public sealed class BootstrapReportTests
{
    [AgentFact]
    public async Task Reports_each_requested_asset_stack_component_and_manual_action()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var source = Path.Combine(fixture.Workspace, "src");
        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(source, "Example.cs"), "class Example {}");
        var architecture = Path.Combine(fixture.Workspace, "architecture");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, architecture);
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Bootstrap the workspace: create only the requested scaffold directories and empty-directory markers; " +
            "detect existing code; and check tooling and MCP readiness. My IDE is unknown. I decline all tool " +
            "installations, configuration, candidate assets, governance, and extraction. Report every requested " +
            "asset and component as a separate Markdown table row with columns for item, action, outcome, " +
            "diagnostic or evidence, and next step when not ready.";

        var report = await fixture.RunAgent(prompt);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, architecture));
        foreach (var item in new[] { "adrs", "baseline", "flows", "generated", "governance", "guides",
            "model", "c3-components", "l4", "patterns", "likec4.config.json", "folder-structure.md",
            "specification.c4", "nfr-baselines.yml", "traceability.yml", "Example.cs", "Example.csproj",
            "likec4", "plantuml", "architecture-likec4", "architecture-plantuml", "architecture-dotnet-evidence",
            "dotnet-architecture-evidence", "mcp", "install", "connect", "pending", "extension", "next" })
            Assert.True(report.Contains(item, StringComparison.OrdinalIgnoreCase), $"Missing {item}:{Environment.NewLine}{report}");
        Assert.True(report.Contains("configur", StringComparison.OrdinalIgnoreCase) ||
            report.Contains("register", StringComparison.OrdinalIgnoreCase), report);
        var rows = report.Split('\n').Where(line => line.Count(character => character == '|') >= 5).ToArray();
        foreach (var item in new[] { "adrs", "baseline", "flows/l4", "generated", "governance", "guides",
            "c3-components", "model/l4", "patterns", "likec4.config.json", "folder-structure.md",
            "specification.c4", "nfr-baselines.yml", "traceability.yml", "architecture-likec4",
            "architecture-plantuml", "architecture-dotnet-evidence" })
        {
            var row = rows.FirstOrDefault(line => line.Replace('\\', '/').Contains(item, StringComparison.OrdinalIgnoreCase));
            Assert.True(row is not null, $"Missing separate row for {item}:{Environment.NewLine}{report}");
            Assert.True(new[] { "created", "reused", "pending", "conflict", "failed", "declined", "blocked" }
                .Any(state => row.Contains(state, StringComparison.OrdinalIgnoreCase)), row);
        }
        foreach (var tool in new[] { "likec4", "plantuml" })
            Assert.Contains(rows, row => row.Contains(tool, StringComparison.OrdinalIgnoreCase) &&
                row.Contains("cli", StringComparison.OrdinalIgnoreCase));
    }
}
