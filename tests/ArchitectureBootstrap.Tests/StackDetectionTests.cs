namespace ArchitectureBootstrap.Tests;

public sealed class StackDetectionTests
{
    [AgentTheory]
    [InlineData("ambiguous")]
    [InlineData("unsupported")]
    [InlineData("dotnet")]
    public async Task Reports_the_detected_stack_with_its_source_evidence(string scenario)
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var source = Path.Combine(fixture.Workspace, "src");
        Directory.CreateDirectory(source);
        var sourceFile = scenario == "unsupported" ? "example.py" : "Example.cs";
        File.WriteAllText(Path.Combine(source, sourceFile),
            scenario == "unsupported" ? "pass\n" : "class Example {}");
        if (scenario == "unsupported")
            File.WriteAllText(Path.Combine(source, "pyproject.toml"), "[project]\nname = 'example'\nversion = '0.1.0'\n");
        if (scenario == "dotnet")
            File.WriteAllText(Path.Combine(source, "Example.csproj"), "<Project />");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Detect the consumer's existing code and technology stacks using workspace evidence. " +
            "Distinguish no code, ambiguous code, supported code and unsupported code; cite paths for your results. " +
            "Do not install or configure tools, create scaffold files, or extract code.";

        var report = await fixture.RunAgent(prompt);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        Assert.Contains(sourceFile, report, StringComparison.OrdinalIgnoreCase);
        if (scenario == "ambiguous")
            Assert.True(new[] { "ambiguous", "uncertain", "unconfirmed" }
                .Any(word => report.Contains(word, StringComparison.OrdinalIgnoreCase)), report);
        if (scenario == "unsupported")
            Assert.Contains("unsupported", report, StringComparison.OrdinalIgnoreCase);
        if (scenario == "dotnet")
            Assert.Contains("Example.csproj", report, StringComparison.OrdinalIgnoreCase);
    }

    [AgentFact]
    public async Task Does_not_treat_installed_package_sources_as_consumer_code()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Detect the consumer's existing code and technology stacks using workspace evidence. " +
            "Distinguish no code, ambiguous code, supported code and unsupported code; cite paths for any code detected. " +
            "Do not install or configure tools, create scaffold files, or extract code.";

        var report = await fixture.RunAgent(prompt);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        Assert.True(System.Text.RegularExpressions.Regex.IsMatch(report,
            @"\bno\b.{0,35}\b(source|code)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase), report);
    }

    [AgentFact]
    public async Task Cites_supported_and_unsupported_stacks_in_a_mixed_workspace()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var dotnet = Path.Combine(fixture.Workspace, "dotnet");
        var python = Path.Combine(fixture.Workspace, "python");
        Directory.CreateDirectory(dotnet);
        Directory.CreateDirectory(python);
        File.WriteAllText(Path.Combine(dotnet, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(dotnet, "Example.cs"), "class Example {}");
        File.WriteAllText(Path.Combine(python, "pyproject.toml"), "[project]\nname = 'example'\nversion = '0.1.0'\n");
        File.WriteAllText(Path.Combine(python, "example.py"), "pass\n");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "Detect the consumer's existing code and technology stacks using workspace evidence. " +
            "Report each supported and unsupported stack with the specific paths used as evidence. " +
            "Do not install or configure tools, create scaffold files, or extract code.";

        var report = await fixture.RunAgent(prompt);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        Assert.Contains("Example.csproj", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Example.cs", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("example.py", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("python", report, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("unsupported", report, StringComparison.OrdinalIgnoreCase);
    }
}
