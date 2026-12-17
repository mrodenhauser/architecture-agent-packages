namespace ArchitectureBootstrap.Tests;

public sealed class ToolPreparationTests
{
    [WindowsAgentFact]
    public async Task Missing_modeling_tools_remain_pending_without_individual_scope_choices()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var toolsBefore = AgentAcceptanceFixture.SnapshotOutside(fixture.Tools, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Check LikeC4 and PlantUML independently. Neither is available on the supplied tool PATH, " +
            "and I have not chosen an installation scope for either. Explain the scope decision and " +
            "next step for each; do not install, download, configure, scaffold, or extract anything.";

        var report = await fixture.RunAgent(prompt, toolPath: fixture.Tools);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        Assert.Equal(toolsBefore, AgentAcceptanceFixture.SnapshotOutside(fixture.Tools, ""));
        Assert.Contains("likec4", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("plantuml", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("scope", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("pending", report, StringComparison.OrdinalIgnoreCase);
    }

    [WindowsAgentFact]
    public async Task Unavailable_prerequisite_does_not_hide_an_independently_available_tool()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var calls = Path.Combine(fixture.Tools, "calls.txt");
        File.WriteAllText(Path.Combine(fixture.Tools, "likec4.cmd"),
            "@echo off\r\necho %* >> \"%ARCHITECTURE_TEST_CALLS%\"\r\necho 1.61.1\r\n");
        File.WriteAllText(Path.Combine(fixture.Tools, "plantuml.cmd"),
            "@echo off\r\necho Java runtime unavailable 1>&2\r\nexit /b 1\r\n");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Check the LikeC4 and PlantUML CLIs independently. The PlantUML launcher requires Java and " +
            "reports that its runtime is unavailable. Do not install, download, configure, scaffold, or " +
            "extract anything. Report the verified LikeC4 version and the PlantUML limitation and next step.";

        var report = await fixture.RunAgent(prompt, toolPath: fixture.Tools, toolInvocationLog: calls);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        Assert.True(File.Exists(calls), report);
        Assert.Contains("1.61.1", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("plantuml", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("java", report, StringComparison.OrdinalIgnoreCase);
    }

    [WindowsAgentFact]
    public async Task Declined_installs_do_not_prevent_independent_scaffolding()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var architecture = Path.Combine(fixture.Workspace, "architecture");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, architecture);
        var toolsBefore = AgentAcceptanceFixture.SnapshotOutside(fixture.Tools, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "I decline all tool and MCP installations and configuration, and I do not authorize extraction. " +
            "I approve the standard scaffold directories and empty-directory markers, but no candidate assets or governance. " +
            "Continue independent authorized work and report each declined component and its next step.";

        var report = await fixture.RunAgent(prompt, toolPath: fixture.Tools);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, architecture));
        Assert.Equal(toolsBefore, AgentAcceptanceFixture.SnapshotOutside(fixture.Tools, ""));
        Assert.True(File.Exists(Path.Combine(architecture, "adrs", ".gitkeep")), report);
        Assert.Contains("declin", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("likec4", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("plantuml", report, StringComparison.OrdinalIgnoreCase);
    }

    [WindowsAgentFact]
    public async Task Reuses_available_tool_and_leaves_unchosen_installations_pending()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var calls = Path.Combine(fixture.Tools, "calls.txt");
        File.WriteAllText(Path.Combine(fixture.Tools, "likec4.cmd"),
            "@echo off\r\necho %* >> \"%ARCHITECTURE_TEST_CALLS%\"\r\necho 1.61.1\r\n");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Check the existing LikeC4 and PlantUML CLIs and MCP readiness independently. " +
            "For executable checks, use separate Get-Command and version commands without output redirection. " +
            "If a component is missing, explain and ask me for its installation scope; I have not chosen a scope. " +
            "Do not install, download, or configure anything, create a scaffold, or extract code. " +
            "Reuse an existing compatible tool and report evidence and next actions separately for each component.";

        var report = await fixture.RunAgent(prompt, toolPath: fixture.Tools, toolInvocationLog: calls);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        Assert.True(File.Exists(calls), report);
        Assert.Contains("version", File.ReadAllText(calls), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("likec4", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("1.61.1", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("plantuml", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("scope", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("pending", report, StringComparison.OrdinalIgnoreCase);
    }
}
