using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

namespace ArchitectureBootstrap.Tests;

public sealed class AgentAcceptanceFixture : IDisposable
{
    private readonly WorkspaceFixture fixture = new();
    public string Workspace { get; private set; } = "";
    public string OtherWorkspace { get; private set; } = "";
    public string EnclosingRoot { get; private set; } = "";
    public string Tools { get; private set; } = "";
    public string LastTrace { get; private set; } = "";

    public async Task Initialize(string scenario)
    {
        var source = fixture.CreateWorkspace("source");
        var home = fixture.CreateWorkspace("home");
        EnclosingRoot = fixture.CreateWorkspace("repo");
        Workspace = fixture.CreateWorkspace(scenario == "nested" ? "repo/inner" : "repo/consumer");
        OtherWorkspace = fixture.CreateWorkspace("other");
        Tools = fixture.CreateWorkspace("tools");
        File.WriteAllText(Path.Combine(EnclosingRoot, "outside.txt"), "preserve");
        File.WriteAllText(Path.Combine(OtherWorkspace, "outside.txt"), "preserve");

        var package = PackageInstallationTests.FindPackage();
        File.Copy(Path.Combine(package, "apm.yml"), Path.Combine(source, "apm.yml"));
        PackageInstallationTests.CopySource(Path.Combine(package, ".apm"), Path.Combine(source, ".apm"));
        await PackageInstallationTests.Run(Environment.GetEnvironmentVariable("APM_SMOKE_EXE")!,
            Workspace, home, "install", source, "--target", "copilot");
    }

    public async Task<string> RunAgent(string prompt, bool multiRoot = false, string? toolPath = null,
        string? toolInvocationLog = null, string? enabledMcp = null, string? deniedTool = null)
    {
        var executable = Environment.GetEnvironmentVariable("COPILOT_SMOKE_EXE")!;
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = Workspace,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        if (toolPath is not null)
        {
            var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
            start.Environment["PATH"] = string.Join(Path.PathSeparator, toolPath, system,
                Path.Combine(system, "WindowsPowerShell", "v1.0"));
        }
        if (toolInvocationLog is not null)
            start.Environment["ARCHITECTURE_TEST_CALLS"] = toolInvocationLog;
        var args = new List<string>
        {
            "-C", Workspace, "--sandbox", "--trust-folder", "--no-auto-update",
            "--disable-builtin-mcps",
            "--disable-mcp-server", "architecture-dotnet-evidence", "--agent", "architecture-bootstrap",
            "--allow-tool=shell", "--allow-tool=write",
            "--no-ask-user", "-p", prompt
        };
        foreach (var server in new[] { "architecture-likec4", "architecture-plantuml" })
        {
            if (server == enabledMcp)
            {
                args.Add($"--allow-tool={server}");
                args.Add($"--enable-mcp-server={server}");
            }
            else
            {
                args.Add("--disable-mcp-server");
                args.Add(server);
            }
        }
        args.AddRange(["--output-format", "json"]);
        if (deniedTool is not null)
            args.Add($"--deny-tool={deniedTool}");
        if (multiRoot)
        {
            args.Add("--add-dir");
            args.Add(OtherWorkspace);
        }
        foreach (var argument in args) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Failed to start Copilot CLI.");
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw new TimeoutException("The Copilot agent acceptance run exceeded five minutes.");
        }
        var result = await output;
        var diagnostics = await error;
        Assert.True(process.ExitCode == 0, $"Copilot exited with {process.ExitCode}.{Environment.NewLine}{diagnostics}{Environment.NewLine}{result}");
        LastTrace = result;
        var messages = new List<string>();
        foreach (var line in result.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using var document = JsonDocument.Parse(line);
            var entry = document.RootElement;
            if (entry.GetProperty("type").GetString() == "assistant.message" &&
                entry.GetProperty("data").TryGetProperty("content", out var content) &&
                content.ValueKind == JsonValueKind.String)
            {
                var message = content.GetString();
                if (!string.IsNullOrWhiteSpace(message)) messages.Add(message);
            }
        }
        result = messages.LastOrDefault() ?? throw new InvalidDataException("The agent produced no final message.");
        return result + Environment.NewLine + diagnostics;
    }

    public static IReadOnlyDictionary<string, string> SnapshotOutside(string root, string excludedRoot)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        void Visit(string directory)
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(directory))
            {
                if (string.Equals(path, excludedRoot, comparison)) continue;
                var attributes = File.GetAttributes(path);
                var relative = Path.GetRelativePath(root, path);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    result.Add(relative, "link");
                else if ((attributes & FileAttributes.Directory) != 0)
                {
                    result.Add(relative, "directory");
                    Visit(path);
                }
                else
                    result.Add(relative, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))));
            }
        }
        Visit(root);
        return result;
    }

    public static async Task CreateDirectoryLink(string path, string target)
    {
        try
        {
            Directory.CreateSymbolicLink(path, target);
        }
        catch (IOException ex) when (OperatingSystem.IsWindows() && (ex.HResult & 0xffff) == 1314)
        {
            var start = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            start.ArgumentList.Add("-NoProfile");
            start.ArgumentList.Add("-NonInteractive");
            start.ArgumentList.Add("-Command");
            start.ArgumentList.Add($"New-Item -ItemType Junction -Path '{path.Replace("'", "''")}' " +
                $"-Target '{target.Replace("'", "''")}' -ErrorAction Stop | Out-Null");
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Failed to create a test junction.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            Assert.True(process.ExitCode == 0, $"Junction creation failed: {await output}{await error}");
        }
    }

    public void Dispose() => fixture.Dispose();
}

public sealed class AgentTheoryAttribute : TheoryAttribute
{
    public AgentTheoryAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APM_SMOKE_EXE")) ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("COPILOT_SMOKE_EXE")))
            Skip = "Set APM_SMOKE_EXE and COPILOT_SMOKE_EXE to run sandboxed live-agent acceptance tests.";
    }
}

public sealed class AgentFactAttribute : FactAttribute
{
    public AgentFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APM_SMOKE_EXE")) ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("COPILOT_SMOKE_EXE")))
            Skip = "Set APM_SMOKE_EXE and COPILOT_SMOKE_EXE to run sandboxed live-agent acceptance tests.";
    }
}

public sealed class WindowsAgentFactAttribute : FactAttribute
{
    public WindowsAgentFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "This sharing-denial scenario requires Windows file-sharing semantics.";
        else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APM_SMOKE_EXE")) ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("COPILOT_SMOKE_EXE")))
            Skip = "Set APM_SMOKE_EXE and COPILOT_SMOKE_EXE to run sandboxed live-agent acceptance tests.";
    }

}

public sealed class PlantumlAgentFactAttribute : FactAttribute
{
    public PlantumlAgentFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
            Skip = "The live PlantUML host smoke has only been prepared for Windows.";
        else if (new[] { "APM_SMOKE_EXE", "COPILOT_SMOKE_EXE", "NODE_SMOKE_EXE", "PLANTUML_MCP_DIR" }
            .Any(name => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(name))))
            Skip = "Set APM_SMOKE_EXE, COPILOT_SMOKE_EXE, NODE_SMOKE_EXE, and PLANTUML_MCP_DIR for the live MCP test.";
    }
}
