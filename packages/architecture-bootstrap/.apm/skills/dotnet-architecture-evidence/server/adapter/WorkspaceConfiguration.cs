namespace ArchitectureBootstrap.DotNet;

public static class WorkspaceConfiguration
{
    public static string Resolve(string[] args, Func<string, string?> readEnvironment)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(readEnvironment);
        var workspace = args switch
        {
            ["--workspace", var path] => path,
            ["--workspace-from-environment"] => readEnvironment("ARCHITECTURE_EVIDENCE_WORKSPACE"),
            _ => null
        };
        if (string.IsNullOrWhiteSpace(workspace) || !Path.IsPathFullyQualified(workspace))
            throw new ArgumentException("Supply an absolute workspace with --workspace, or set ARCHITECTURE_EVIDENCE_WORKSPACE and use --workspace-from-environment.");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(workspace));
    }
}
