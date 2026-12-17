using System.ComponentModel;
using ArchitectureBootstrap.DotNet;
using ArchitectureBootstrap.Evidence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Server;

string workspaceRoot;
try
{
    workspaceRoot = WorkspaceConfiguration.Resolve(args, Environment.GetEnvironmentVariable);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    DisableDefaults = true,
    Args = []
});
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithTools(new SyntaxTools(workspaceRoot));
await builder.Build().RunAsync();
return 0;

[McpServerToolType]
internal sealed class SyntaxTools(string workspaceRoot)
{
    [McpServerTool(Name = "describe_workspace", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Return the configured absolute workspace root so the caller can verify it before extraction.")]
    public ConfiguredWorkspace DescribeWorkspace() => new(workspaceRoot);

    [McpServerTool(Name = "extract_csharp_syntax", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Extract bounded, explicitly partial C# syntax facts and unevaluated project reference declarations from selected local files. No project evaluation or semantic dependency resolution is performed.")]
    public SyntaxPage Extract(
        [Description("Workspace-relative C# project file.")] string projectPath,
        [Description("Explicit workspace-relative C# source paths, at most 100.")] string[] sourcePaths,
        [Description("Zero-based page offset.")] int offset,
        [Description("Number of source files in this page, between 1 and 25.")] int pageSize,
        [Description("Input digest from the first page, required for later pages.")] string? expectedInputDigest,
        [Description("True only after confirming the workspace is trusted.")] bool trustedWorkspace,
        [Description("True only after obtaining explicit approval for this extraction.")] bool extractionApproved,
        CancellationToken cancellationToken) =>
        RoslynSyntaxExtractor.Extract(new(workspaceRoot, projectPath, sourcePaths, offset, pageSize,
            expectedInputDigest, trustedWorkspace, extractionApproved), cancellationToken);

    [McpServerTool(Name = "extract_project_evidence", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Evaluate one trusted C# project in a local isolated Docker container and return explicitly partial, language-neutral evidence. The entire workspace is mounted read-only; external references and build bindings remain unresolved.")]
    public Task<EvidenceBundle> ExtractProjectEvidence(
        [Description("Workspace-relative C# project file.")] string projectPath,
        [Description("Confirmed workspace-relative roots included in the evidence snapshot.")] string[] scopeRoots,
        [Description("Workspace-relative paths excluded from the evidence snapshot. The container can still read the entire workspace.")] string[] excludedRoots,
        [Description("True only after confirming the workspace is trusted.")] bool trustedWorkspace,
        [Description("True only after explicit approval to extract code evidence.")] bool extractionApproved,
        [Description("True only after informed approval to evaluate this project's build logic in Docker.")] bool evaluationApproved,
        [Description("True only after confirming Docker Desktop's local daemon and read-only workspace access are acceptable.")] bool localDockerConfirmed,
        CancellationToken cancellationToken) =>
        RunProjectOperation(() => ProjectEvidenceExtractor.ExtractAsync(new(workspaceRoot, projectPath, scopeRoots, excludedRoots,
            trustedWorkspace, extractionApproved, evaluationApproved, localDockerConfirmed), cancellationToken));

    [McpServerTool(Name = "publish_project_evidence", ReadOnly = false, Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("With separate publication approval, evaluate one trusted C# project in local isolated Docker and publish a partial neutral evidence generation.")]
    public Task<PartialPublicationResult> PublishProjectEvidence(
        [Description("Workspace-relative C# project file.")] string projectPath,
        [Description("Confirmed workspace-relative roots included in the evidence snapshot.")] string[] scopeRoots,
        [Description("Workspace-relative paths excluded from the snapshot, including architecture/generated/evidence. The container can still read the entire workspace.")] string[] excludedRoots,
        [Description("True only after confirming the workspace is trusted.")] bool trustedWorkspace,
        [Description("True only after explicit approval to extract code evidence.")] bool extractionApproved,
        [Description("True only after informed approval to evaluate this project's build logic in Docker.")] bool evaluationApproved,
        [Description("True only after confirming Docker Desktop's local daemon and read-only workspace access are acceptable.")] bool localDockerConfirmed,
        [Description("True only after separately approving publication under architecture/generated/evidence.")] bool publicationApproved,
        CancellationToken cancellationToken) =>
        RunProjectOperation(() => ProjectEvidenceExtractor.PublishAsync(new(workspaceRoot, projectPath, scopeRoots, excludedRoots,
            trustedWorkspace, extractionApproved, evaluationApproved, localDockerConfirmed),
            publicationApproved, cancellationToken));

    private static async Task<T> RunProjectOperation<T>(Func<Task<T>> operation)
    {
        try
        {
            return await operation();
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException
            or ArgumentException or TimeoutException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            throw new McpException(ex.Message, ex);
        }
    }

    [McpServerTool(Name = "extract_partial_evidence", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Collect selected syntax and in-scope semantic references into a partial language-neutral bundle. Project evaluation, external references, and publication are not performed.")]
    public EvidenceBundle ExtractPartialEvidence(
        [Description("Workspace-relative C# project file.")] string projectPath,
        [Description("Explicit workspace-relative C# source paths, at most 100.")] string[] sourcePaths,
        [Description("Confirmed workspace-relative roots included in the input snapshot.")] string[] scopeRoots,
        [Description("Workspace-relative paths excluded from the input snapshot.")] string[] excludedRoots,
        [Description("True only after confirming the workspace is trusted.")] bool trustedWorkspace,
        [Description("True only after obtaining explicit approval for this extraction.")] bool extractionApproved,
        CancellationToken cancellationToken) =>
        RoslynEvidenceAssembler.Extract(new(workspaceRoot, projectPath, sourcePaths, 0, 25, null,
            trustedWorkspace, extractionApproved), scopeRoots, excludedRoots, cancellationToken);

    [McpServerTool(Name = "publish_partial_evidence", ReadOnly = false, Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("With separate extraction and publication approval, publish a partial neutral evidence generation. No project evaluation or external dependency resolution is performed.")]
    public PartialPublicationResult PublishPartialEvidence(
        [Description("Workspace-relative C# project file.")] string projectPath,
        [Description("Explicit workspace-relative C# source paths, at most 100.")] string[] sourcePaths,
        [Description("Confirmed workspace-relative roots included in the input snapshot.")] string[] scopeRoots,
        [Description("Workspace-relative paths excluded from the input snapshot, including the generated evidence directory.")] string[] excludedRoots,
        [Description("True only after confirming the workspace is trusted.")] bool trustedWorkspace,
        [Description("True only after obtaining explicit approval for this extraction.")] bool extractionApproved,
        [Description("True only after obtaining separate approval to publish generated evidence.")] bool publicationApproved,
        CancellationToken cancellationToken) =>
        RoslynEvidenceAssembler.Publish(new(workspaceRoot, projectPath, sourcePaths, 0, 25, null,
            trustedWorkspace, extractionApproved), scopeRoots, excludedRoots, publicationApproved, cancellationToken);
}

public sealed record ConfiguredWorkspace(string WorkspaceRoot);
