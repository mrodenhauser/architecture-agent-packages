using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ArchitectureBootstrap.Evidence;

namespace ArchitectureBootstrap.DotNet;

public sealed record ProjectEvidenceRequest(
    string WorkspaceRoot, string ProjectPath, IReadOnlyList<string> ScopeRoots,
    IReadOnlyList<string> ExcludedRoots, bool TrustedWorkspace, bool ExtractionApproved,
    bool EvaluationApproved, bool LocalDockerConfirmed);

internal sealed record EvaluatedReference(string Key, string Name);
internal sealed record EvaluatedProject(IReadOnlyList<EvidenceInput> Inputs,
    IReadOnlyList<EvaluatedReference> References, IReadOnlyList<EvidenceOmission> Omissions);

public static class ProjectEvidenceExtractor
{
    private const string Image = "sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71";
    private const string DockerHost = "npipe:////./pipe/dockerDesktopLinuxEngine";
    private const int OutputLimit = 2 * 1024 * 1024;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    public static async Task<PartialPublicationResult> PublishAsync(ProjectEvidenceRequest request,
        bool publicationApproved, CancellationToken cancellationToken = default)
    {
        if (!publicationApproved)
            throw new InvalidOperationException("Explicit evidence publication approval is required.");
        var bundle = await ExtractAsync(request, cancellationToken);
        var published = EvidencePublisher.Publish(request.WorkspaceRoot, bundle, null, cancellationToken);
        var freshness = EvidencePublisher.VerifyCurrent(request.WorkspaceRoot, null);
        return new(published.ManifestPath, published.BundlePath, bundle.Completeness,
            freshness.Status.ToString(), freshness.Reason);
    }

    public static async Task<EvidenceBundle> ExtractAsync(ProjectEvidenceRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        if (!request.TrustedWorkspace || !request.ExtractionApproved || !request.EvaluationApproved || !request.LocalDockerConfirmed)
            throw new InvalidOperationException("Workspace trust, explicit extraction and project evaluation approvals, and local Docker confirmation are required.");
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Isolated project evaluation currently requires local Docker Desktop for Windows.");
        if (!Path.IsPathFullyQualified(request.WorkspaceRoot) || !EvidenceValidator.IsRelativePath(request.ProjectPath) ||
            !request.ProjectPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("A physical absolute workspace and workspace-relative C# project are required.");

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(request.WorkspaceRoot));
        if (root.Contains(',') || root.Contains('\n') || root.Contains('\r'))
            throw new InvalidDataException("The workspace path cannot be safely represented as a Docker mount.");
        var project = request.ProjectPath.Replace('\\', '/');
        var inputs = EvidenceManifest.CaptureInputs(root, request.ScopeRoots, request.ExcludedRoots, cancellationToken);
        if (!inputs.Any(input => string.Equals(input.Path, project, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("The project must be a physical file in the selected scope.");

        var name = "architecture-evidence-" + Guid.NewGuid().ToString("N");
        var arguments = new[]
        {
            "--host", DockerHost, "run", "--rm", "--name", name, "--pull=never", "--platform=linux/amd64",
            "--network=none", "--read-only", "--cap-drop=ALL", "--security-opt=no-new-privileges",
            "--pids-limit=64", "--memory=512m", "--cpus=1", "--user=65534:65534",
            "--tmpfs", "/tmp:rw,noexec,nosuid,nodev,size=128m",
            "--env", "DOTNET_CLI_HOME=/tmp", "--env", "DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1",
            "--env", "DOTNET_CLI_TELEMETRY_OPTOUT=1",
            "--mount", $"type=bind,source={root},target=/workspace,readonly,bind-recursive=readonly,bind-propagation=rprivate",
            "--workdir", "/workspace", "--entrypoint", "dotnet", Image,
            "msbuild", "/workspace/" + project, "-getItem:Compile,ProjectReference,PackageReference",
            "-getProperty:TargetFramework,TargetFrameworks", "-nologo"
        };
        var launched = false;
        try
        {
            var result = await RunDockerAsync(arguments, Timeout, cancellationToken, () => launched = true);
            if (result.ExitCode != 0)
                throw new InvalidDataException($"Isolated project evaluation failed: {Diagnostic(result)}");
            (string[] Sources, EvaluatedProject Project) evaluation;
            try
            {
                evaluation = ParseEvaluation(result.Output, project, inputs);
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                throw new InvalidDataException("Project evaluation did not return valid MSBuild JSON.", ex);
            }
            return RoslynEvidenceAssembler.Extract(
                new(root, project, evaluation.Sources, 0, 25, null, true, true),
                request.ScopeRoots, request.ExcludedRoots, evaluation.Project, cancellationToken);
        }
        finally
        {
            if (launched)
                await CleanupAsync(name);
        }
    }

    private static (string[] Sources, EvaluatedProject Project) ParseEvaluation(
        string output, string project, IReadOnlyList<EvidenceInput> inputs)
    {
        using var document = JsonDocument.Parse(output);
        var items = document.RootElement.GetProperty("Items");
        var sources = new List<string>();
        foreach (var item in items.GetProperty("Compile").EnumerateArray())
        {
            var fullPath = item.GetProperty("FullPath").GetString();
            if (fullPath is null || !fullPath.StartsWith("/workspace/", StringComparison.Ordinal))
                throw new InvalidDataException("Project evaluation selected a source outside the workspace.");
            var path = fullPath["/workspace/".Length..];
            if (!EvidenceValidator.IsRelativePath(path) || !path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Project evaluation selected an invalid source path.");
            if (!inputs.Any(input => string.Equals(input.Path, path, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Project evaluation selected a source outside the confirmed evidence scope.");
            sources.Add(path);
            if (sources.Count > 100)
                throw new InvalidDataException("Project evaluation exceeds the 100-source limit.");
        }
        if (sources.Count == 0)
            throw new InvalidDataException("Project evaluation returned no C# source files.");

        var references = new List<EvaluatedReference>();
        foreach (var type in new[] { "ProjectReference", "PackageReference" })
        {
            foreach (var item in items.GetProperty(type).EnumerateArray())
            {
                var identity = item.GetProperty("Identity").GetString();
                if (string.IsNullOrWhiteSpace(identity) || identity.Length > 512 || references.Count >= 1000)
                    throw new InvalidDataException("Project evaluation returned invalid or excessive references.");
                var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(type + "\0" + identity))).ToLowerInvariant();
                references.Add(new("evaluated:" + key, identity));
            }
        }
        if (references.Select(reference => reference.Key).Distinct(StringComparer.Ordinal).Count() != references.Count)
            throw new InvalidDataException("Project evaluation returned duplicate references.");
        var omissions = new[]
        {
            new EvidenceOmission(project, "Evaluation uses the pinned .NET 10 SDK and default build configuration; other SDKs, configurations, and target frameworks were not evaluated."),
            new EvidenceOmission(project, "Project and package references, generated source, compilation options, and external dependency state were not resolved; semantic bindings are conditional."),
            new EvidenceOmission(project, "Project evaluation can read the entire mounted workspace, including files outside the selected evidence scope; external imports and dependency state are not captured.")
        };
        return (sources.ToArray(), new(inputs, references, omissions));
    }

    private sealed record ProcessResult(int ExitCode, string Output, string Error);

    private static async Task<ProcessResult> RunDockerAsync(string[] arguments, TimeSpan timeout,
        CancellationToken cancellationToken, Action? onStarted = null)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var start = new ProcessStartInfo("docker")
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.Environment.Remove("DOCKER_CONTEXT");
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new IOException("Docker could not be started.");
        onStarted?.Invoke();
        var output = ReadBoundedAsync(process.StandardOutput, deadline);
        var error = ReadBoundedAsync(process.StandardError, deadline);
        try
        {
            await process.WaitForExitAsync(deadline.Token);
            return new(process.ExitCode, await output, await error);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Docker evaluation timed out or exceeded its output limit.");
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, CancellationTokenSource deadline)
    {
        var result = new StringBuilder();
        var buffer = new char[4096];
        while (true)
        {
            var count = await reader.ReadAsync(buffer.AsMemory(), deadline.Token);
            if (count == 0) return result.ToString();
            if (result.Length + count > OutputLimit)
            {
                await deadline.CancelAsync();
                throw new InvalidDataException("Docker output exceeded its limit.");
            }
            result.Append(buffer, 0, count);
        }
    }

    private static async Task CleanupAsync(string name)
    {
        var result = await RunDockerAsync(["--host", DockerHost, "rm", "--force", name],
            TimeSpan.FromSeconds(15), CancellationToken.None);
        if (result.ExitCode != 0 && !result.Error.Contains("No such container", StringComparison.OrdinalIgnoreCase))
            throw new IOException($"Could not clean up evaluation container {name}: {Diagnostic(result)}");
    }

    private static string Diagnostic(ProcessResult result)
    {
        var text = string.IsNullOrWhiteSpace(result.Error) ? result.Output : result.Error;
        text = text.Trim();
        return text.Length <= 2000 ? text : text[..2000] + "...";
    }
}
