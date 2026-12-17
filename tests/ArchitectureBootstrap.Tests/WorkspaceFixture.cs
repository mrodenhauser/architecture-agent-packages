namespace ArchitectureBootstrap.Tests;

public sealed class WorkspaceFixture : IDisposable
{
    public string Root { get; } = Path.Combine(
        Path.GetTempPath(), $"ab-{Guid.NewGuid():N}");

    public WorkspaceFixture()
    {
        Directory.CreateDirectory(Root);
    }

    public sealed class InteractionFixture(IEnumerable<string> responses)
    {
        private readonly Queue<string> responses = new(responses);
        public List<string> Prompts { get; } = [];

        public string Ask(string prompt)
        {
            Prompts.Add(prompt);
            if (!responses.TryDequeue(out var response))
            {
                throw new InvalidOperationException($"No scripted response for: {prompt}");
            }

            return response;
        }
    }

    public string CreateWorkspace(string relativePath)
    {
        var path = Path.GetFullPath(Path.Combine(Root, relativePath));
        if (!path.StartsWith(Root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("The workspace must be inside the test fixture.", nameof(relativePath));
        }

        Directory.CreateDirectory(path);
        return path;
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }
}
