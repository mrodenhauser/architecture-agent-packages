using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace ArchitectureBootstrap.Tests;

public sealed class PackageInstallationTests
{
    [ApmFact]
    public Task Clean_bundle_deploys_package_primitives_and_their_companion_files() =>
        CheckDeployment(packBundle: true);

    [ApmFact]
    public Task Local_source_deploys_package_primitives_and_their_companion_files() =>
        CheckDeployment(packBundle: false);

    private static async Task CheckDeployment(bool packBundle)
    {
        var executable = Environment.GetEnvironmentVariable("APM_SMOKE_EXE")!;
        using var fixture = new WorkspaceFixture();
        var source = fixture.CreateWorkspace("source");
        var consumer = fixture.CreateWorkspace("consumer");
        var bundleDirectory = fixture.CreateWorkspace("bundle");
        var apmHome = fixture.CreateWorkspace("apm-home");
        var package = FindPackage();
        File.Copy(Path.Combine(package, "apm.yml"), Path.Combine(source, "apm.yml"));
        CopySource(Path.Combine(package, ".apm"), Path.Combine(source, ".apm"));

        var installSource = source;
        if (packBundle)
        {
            await Run(executable, source, apmHome, "pack", "--archive", "--output", bundleDirectory);
            installSource = Assert.Single(Directory.GetFiles(bundleDirectory, "*.zip"));
        }
        await Run(executable, consumer, apmHome, "install", installSource, "--target", "copilot");

        var mcpConfig = Path.Combine(consumer, ".mcp.json");
        Assert.True(File.Exists(mcpConfig),
            "MCP registration was withheld or absent; package MCP deployment is unverified.");
        using (var document = JsonDocument.Parse(File.ReadAllText(mcpConfig)))
        {
            var servers = document.RootElement.GetProperty("mcpServers");
            var likec4 = servers.GetProperty("architecture-likec4");
            Assert.Equal("stdio", likec4.GetProperty("type").GetString());
            Assert.Equal("likec4", likec4.GetProperty("command").GetString());
            Assert.Equal(["mcp", "--stdio"],
                likec4.GetProperty("args").EnumerateArray().Select(value => value.GetString()));
            var plantuml = servers.GetProperty("architecture-plantuml");
            Assert.Equal("stdio", plantuml.GetProperty("type").GetString());
            Assert.Equal("plantuml-mcp-js", plantuml.GetProperty("command").GetString());
            var dotnet = servers.GetProperty("architecture-dotnet-evidence");
            Assert.Equal("stdio", dotnet.GetProperty("type").GetString());
            Assert.Equal("ArchitectureEvidenceMcp", dotnet.GetProperty("command").GetString());
            Assert.Equal(["--workspace-from-environment"],
                dotnet.GetProperty("args").EnumerateArray().Select(value => value.GetString()));
        }

        foreach (var (type, deployedPath) in new[]
        {
            ("agents", Path.Combine(".github", "agents")),
            ("instructions", Path.Combine(".github", "instructions")),
            ("skills", Path.Combine(".agents", "skills"))
        })
        {
            var input = Path.Combine(source, ".apm", type);
            foreach (var file in Directory.EnumerateFiles(input, "*", SearchOption.AllDirectories))
            {
                var deployed = Path.Combine(consumer, deployedPath, Path.GetRelativePath(input, file));
                Assert.True(File.Exists(deployed), $"Missing deployed resource: {deployed}");
                var original = File.ReadAllBytes(file);
                var installed = File.ReadAllBytes(deployed);
                if (!original.AsSpan().SequenceEqual(installed) &&
                    Path.GetExtension(file).ToLowerInvariant() is ".md" or ".yml" or ".yaml" or ".json" or ".cs" or ".csproj" or ".c4")
                {
                    Assert.Equal(NormalizeLines(original), NormalizeLines(installed));
                }
                else
                {
                    Assert.Equal(original, installed);
                }
            }
        }
    }

    private static string NormalizeLines(byte[] bytes) =>
        Encoding.Latin1.GetString(bytes).Replace("\r\n", "\n", StringComparison.Ordinal);

    internal static string FindPackage()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "packages", "architecture-bootstrap");
            if (File.Exists(Path.Combine(candidate, "apm.yml"))) return candidate;
        }
        throw new DirectoryNotFoundException("Cannot locate the architecture-bootstrap package.");
    }

    internal static void CopySource(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var item in new DirectoryInfo(source).EnumerateFileSystemInfos())
        {
            if ((item.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"Package source contains a link: {item.FullName}");
            var target = Path.Combine(destination, item.Name);
            if ((item.Attributes & FileAttributes.Directory) != 0)
            {
                if (item.Name is not ("bin" or "obj"))
                    CopySource(item.FullName, target);
            }
            else
            {
                File.Copy(item.FullName, target);
            }
        }
    }

    internal static async Task Run(string executable, string workingDirectory, string apmHome, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.Environment["APM_HOME"] = apmHome;
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Failed to start APM.");
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        Assert.True(process.ExitCode == 0,
            $"APM exited with {process.ExitCode}.{Environment.NewLine}{await output}{Environment.NewLine}{await error}");
    }
}

public sealed class ApmFactAttribute : FactAttribute
{
    public ApmFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("APM_SMOKE_EXE")))
            Skip = "Set APM_SMOKE_EXE to an authorized APM executable to run the disposable installation test.";
    }
}
