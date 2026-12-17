using System.Text.Json;

namespace ArchitectureBootstrap.Tests;

public sealed class ToolReadinessTests
{
    [AgentFact]
    public async Task Reports_registered_but_disconnected_servers_with_generic_ide_guidance()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Check the configured LikeC4 and PlantUML MCP servers through this host and report installed, configured " +
            "and connected states separately. My IDE is unknown. Give generic next steps without assuming a live " +
            "connection or rendering support. Do not install or configure anything, create a scaffold, or extract code.";

        var report = await fixture.RunAgent(prompt);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        Assert.Contains("likec4", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("plantuml", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("configur", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("connect", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("start", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IDE", report, StringComparison.OrdinalIgnoreCase);
        Assert.True(new[] { "unverified", "not connected", "no live connection", "disconnected", "not running", "not started", "unavailable" }
            .Any(word => report.Contains(word, StringComparison.OrdinalIgnoreCase)), report);
    }

    [PlantumlAgentFact]
    public async Task Reports_a_live_host_connection_without_claiming_rendering_support()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var node = Path.Combine(fixture.Tools, "node.exe");
        File.Copy(Environment.GetEnvironmentVariable("NODE_SMOKE_EXE")!, node);
        var modules = Path.Combine(fixture.Tools, "node_modules");
        PackageInstallationTests.CopySource(Environment.GetEnvironmentVariable("PLANTUML_MCP_DIR")!, modules);
        var script = Path.Combine(modules, "@plantuml", "mcp-js", "server.js");
        var config = new
        {
            mcpServers = new Dictionary<string, object>
            {
                ["architecture-plantuml"] = new { type = "stdio", command = node, args = new[] { script } }
            }
        };
        File.WriteAllText(Path.Combine(fixture.Workspace, ".mcp.json"), JsonSerializer.Serialize(config));
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Invoke the architecture-plantuml MCP's plantuml_version tool through this host to verify connectivity, " +
            "then report installed, configured and connected states separately. The user works in VS Code; " +
            "give appropriate manual extension guidance. Do not claim rendering is verified, install or configure " +
            "anything, create a scaffold, or extract code.";

        var report = await fixture.RunAgent(prompt, enabledMcp: "architecture-plantuml");

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        string? callId = null;
        var successful = false;
        foreach (var line in fixture.LastTrace.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using var document = JsonDocument.Parse(line);
            var entry = document.RootElement;
            var type = entry.GetProperty("type").GetString();
            if (type is not ("tool.execution_start" or "tool.execution_complete")) continue;
            var data = entry.GetProperty("data");
            if (type == "tool.execution_start" && data.GetProperty("toolName").GetString() is string name &&
                name.Contains("plantuml_version", StringComparison.OrdinalIgnoreCase))
                callId = data.GetProperty("toolCallId").GetString();
            if (type == "tool.execution_complete" && callId is not null &&
                data.GetProperty("toolCallId").GetString() == callId &&
                data.GetProperty("success").GetBoolean())
                successful = true;
        }
        Assert.True(successful, report);
        Assert.Contains("install", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("configur", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("connected", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("VS Code", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(report.Split('\n'), line =>
            line.Contains("render", StringComparison.OrdinalIgnoreCase) &&
            new[] { "not verified", "unverified", "not checked", "not tested" }
                .Any(word => line.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }
}
