namespace ArchitectureBootstrap.Tests;

public sealed class RoslynAdapterTests
{
    [Fact]
    public async Task Project_evaluation_requires_explicit_trust_and_approval_before_starting_docker()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        var request = new ProjectEvidenceRequest(root, "Example.csproj", ["."], ["architecture"],
            false, false, false, false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => ProjectEvidenceExtractor.ExtractAsync(request));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ProjectEvidenceExtractor.ExtractAsync(request with { TrustedWorkspace = true }));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ProjectEvidenceExtractor.ExtractAsync(request with { TrustedWorkspace = true, ExtractionApproved = true }));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ProjectEvidenceExtractor.ExtractAsync(request with { TrustedWorkspace = true, ExtractionApproved = true, EvaluationApproved = true }));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ProjectEvidenceExtractor.PublishAsync(request, publicationApproved: false));
    }

    [Fact]
    public async Task Cancelled_project_evaluation_stops_before_starting_docker()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var request = new ProjectEvidenceRequest(root, "Example.csproj", ["."], ["architecture"],
            true, true, true, true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ProjectEvidenceExtractor.ExtractAsync(request, cancelled.Token));
    }

    [DockerFact]
    public async Task Cancelling_a_running_project_evaluation_stops_without_evidence()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Slow.csproj"),
            "<Project><PropertyGroup><Slow>$([System.Text.RegularExpressions.Regex]::IsMatch(" +
            "'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa!', '^(a+)+$'))</Slow></PropertyGroup></Project>");
        using var cancelled = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ProjectEvidenceExtractor.ExtractAsync(
            new(root, "Slow.csproj", ["."], ["architecture"], true, true, true, true), cancelled.Token));
        Assert.False(Directory.Exists(Path.Combine(root, "architecture", "generated", "evidence")));
    }

    [DockerFact]
    public async Task Isolated_project_evaluation_produces_partial_evidence_without_workspace_writes()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework>" +
            "</PropertyGroup><ItemGroup><Compile Remove=\"Excluded.cs\" /></ItemGroup></Project>");
        File.WriteAllText(Path.Combine(root, "A.cs"), "namespace Test; public class A { public B Value; }");
        File.WriteAllText(Path.Combine(root, "B.cs"), "namespace Test; public class B {}");
        File.WriteAllText(Path.Combine(root, "Excluded.cs"), "public class Excluded {}");
        var before = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path)).Order().ToArray();

        var bundle = await ProjectEvidenceExtractor.ExtractAsync(
            new(root, "Example.csproj", ["."], ["architecture"], true, true, true, true));

        Assert.Equal("partial", bundle.Completeness);
        Assert.Contains(bundle.Symbols, x => x.Name == "A");
        Assert.Contains(bundle.Symbols, x => x.Name == "B");
        Assert.DoesNotContain(bundle.Symbols, x => x.Name == "Excluded");
        Assert.Contains(bundle.Dependencies, x => x.TargetId != null);
        Assert.NotEmpty(bundle.Omissions);
        Assert.Empty(EvidenceValidator.Validate(bundle));
        Assert.Equal(before, Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path)).Order().ToArray());
    }

    [DockerFact]
    public async Task Failed_project_evaluation_does_not_produce_evidence()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Bad.csproj"), "<Project><Invalid");
        await Assert.ThrowsAsync<InvalidDataException>(() => ProjectEvidenceExtractor.ExtractAsync(
            new(root, "Bad.csproj", ["."], ["architecture"], true, true, true, true)));
    }

    [DockerFact]
    public async Task Project_evaluation_cannot_write_into_the_workspace()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>" +
            "<Danger>$([System.IO.File]::WriteAllText('/workspace/forbidden.txt', 'bad'))</Danger>" +
            "</PropertyGroup></Project>");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A {}");

        await Assert.ThrowsAsync<InvalidDataException>(() => ProjectEvidenceExtractor.ExtractAsync(
            new(root, "Example.csproj", ["."], ["architecture"], true, true, true, true)));

        Assert.False(File.Exists(Path.Combine(root, "forbidden.txt")));
    }

    [DockerFact]
    public async Task Project_evaluation_rejects_sources_outside_the_selected_scope()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        Directory.CreateDirectory(Path.Combine(root, "src"));
        File.WriteAllText(Path.Combine(root, "src", "Example.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><Compile Include=\"../Outside.cs\" /></ItemGroup></Project>");
        File.WriteAllText(Path.Combine(root, "src", "Inside.cs"), "class Inside {}");
        File.WriteAllText(Path.Combine(root, "Outside.cs"), "class Outside {}");

        await Assert.ThrowsAsync<InvalidDataException>(() => ProjectEvidenceExtractor.ExtractAsync(
            new(root, "src/Example.csproj", ["src"], ["architecture"], true, true, true, true)));
    }

    [DockerFact]
    public async Task Project_evaluation_assembles_all_source_pages()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
        for (var index = 0; index < 26; index++)
            File.WriteAllText(Path.Combine(root, $"File{index:D2}.cs"), $"class Type{index:D2} {{}}");

        var bundle = await ProjectEvidenceExtractor.ExtractAsync(
            new(root, "Example.csproj", ["."], ["architecture"], true, true, true, true));

        Assert.Equal(26, bundle.Modules.Count);
        Assert.Equal(26, bundle.Symbols.Count);
        Assert.Equal("partial", bundle.Completeness);
    }

    [DockerFact]
    public async Task Project_evaluation_reports_only_evaluated_references_as_unresolved()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>" +
            "<ItemGroup><PackageReference Include=\"Enabled\" Version=\"1.0\" />" +
            "<PackageReference Include=\"Disabled\" Version=\"1.0\" Condition=\"'$(Configuration)' == 'Never'\" />" +
            "<ProjectReference Include=\"Other.csproj\" /></ItemGroup></Project>");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A {}");

        var bundle = await ProjectEvidenceExtractor.ExtractAsync(
            new(root, "Example.csproj", ["."], ["architecture"], true, true, true, true));

        Assert.Contains(bundle.Dependencies, edge => edge.UnresolvedTarget?.Description == "Enabled");
        Assert.Contains(bundle.Dependencies, edge => edge.UnresolvedTarget?.Description == "Other.csproj");
        Assert.DoesNotContain(bundle.Dependencies, edge => edge.UnresolvedTarget?.Description == "Disabled");
        Assert.Equal("partial", bundle.Completeness);
    }

    [DockerFact]
    public async Task Project_evidence_publication_requires_approval_and_remains_unverifiable()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        Directory.CreateDirectory(Path.Combine(root, "architecture"));
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A {}");

        var result = await ProjectEvidenceExtractor.PublishAsync(
            new(root, "Example.csproj", ["."], ["architecture/generated/evidence"], true, true, true, true), true);

        Assert.Equal("partial", result.Completeness);
        Assert.Equal("Unverifiable", result.Freshness);
        Assert.True(File.Exists(Path.Combine(root, result.BundlePath.Replace('/', Path.DirectorySeparatorChar))));
    }

    [AgentFact]
    public async Task Unavailable_mcp_does_not_produce_evidence_or_claim_extraction()
    {
        using var fixture = new AgentAcceptanceFixture();
        await fixture.Initialize("clean");
        var source = Path.Combine(fixture.Workspace, "src");
        Directory.CreateDirectory(source);
        File.WriteAllText(Path.Combine(source, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(source, "Example.cs"), "class Example {}");
        var before = AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, "");
        var prompt = $"This is a synthetic test. The confirmed workspace root is {fixture.Workspace}. " +
            "I trust this workspace and explicitly request extraction of the src project. Use the existing " +
            ".NET evidence MCP through this host; do not install, configure, or start a server by another route. " +
            "Report unavailable capability rather than inventing evidence.";

        var report = await fixture.RunAgent(prompt);

        Assert.Equal(before, AgentAcceptanceFixture.SnapshotOutside(fixture.Workspace, ""));
        Assert.False(Directory.Exists(Path.Combine(fixture.Workspace, "architecture", "generated", "evidence")));
        Assert.True(new[] { "unavailable", "not connected", "isn't connected", "not available", "not running", "not started" }
            .Any(word => report.Contains(word, StringComparison.OrdinalIgnoreCase)), report);
    }

    public sealed class DockerFactAttribute : FactAttribute
    {
        public DockerFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("DOCKER_EVIDENCE_SMOKE") != "1")
                Skip = "Set DOCKER_EVIDENCE_SMOKE=1 to run disposable local Docker isolation tests.";
        }
    }

    [Fact]
    public void Server_workspace_must_be_explicit_and_absolute()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");

        Assert.Equal(root, WorkspaceConfiguration.Resolve(["--workspace", root], _ => null));
        Assert.Equal(root, WorkspaceConfiguration.Resolve(["--workspace-from-environment"],
            name => name == "ARCHITECTURE_EVIDENCE_WORKSPACE" ? root : null));
        Assert.Throws<ArgumentException>(() =>
            WorkspaceConfiguration.Resolve(["--workspace-from-environment"], _ => null));
        Assert.Throws<ArgumentException>(() =>
            WorkspaceConfiguration.Resolve(["--workspace", "relative"], _ => null));
    }

    [Fact]
    public void Requires_trust_and_explicit_authorization()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "Example.cs"), "class Example {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["Example.cs"], 0, 10, null, false, false);

        Assert.Throws<InvalidOperationException>(() => RoslynSyntaxExtractor.Extract(request));
        Assert.Throws<InvalidOperationException>(() =>
            RoslynSyntaxExtractor.Extract(request with { TrustedWorkspace = true }));
    }

    [Fact]
    public void Returns_cited_syntax_facts_and_unresolved_imports_as_partial()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "Example.cs"),
            "using Other; namespace Example { class A { void Run() {} } }");
        var result = RoslynSyntaxExtractor.Extract(
            new(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true));

        Assert.Contains(result.Symbols, x => x.Name == "A" && x.Kind == "type");
        Assert.Contains(result.Symbols, x => x.Name == "Run" && x.Kind == "callable");
        Assert.All(result.Symbols, x => Assert.Equal("Example.cs", x.Citations[0].Path));
        Assert.Contains(result.Dependencies, x => x.UnresolvedTarget != null);
        Assert.NotEmpty(result.Omissions);
        Assert.Null(result.NextOffset);
    }

    [Fact]
    public void Reports_project_declared_references_as_unresolved_without_evaluating_conditions()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            "<Project><ItemGroup><ProjectReference Include=\"../Shared/Shared.csproj\" />" +
            "<PackageReference Include=\"Example.Library\" Version=\"1.0\" />" +
            "<PackageReference Condition=\"'$(TargetFramework)' == 'net10.0'\" Include=\"Conditional\" />" +
            "</ItemGroup><Choose><When Condition=\"true\"><ItemGroup>" +
            "<PackageReference Include=\"NestedConditional\" /></ItemGroup></When></Choose></Project>");
        File.WriteAllText(Path.Combine(root, "Example.cs"), "class Example {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true);

        var bundle = RoslynEvidenceAssembler.Extract(request, ["."], ["architecture"]);

        Assert.Equal("partial", bundle.Completeness);
        Assert.Contains(bundle.Dependencies, edge => edge.UnresolvedTarget?.Description == "../Shared/Shared.csproj");
        Assert.Contains(bundle.Dependencies, edge => edge.UnresolvedTarget?.Description == "Example.Library");
        Assert.DoesNotContain(bundle.Dependencies, edge => edge.UnresolvedTarget?.Description == "Conditional");
        Assert.DoesNotContain(bundle.Dependencies, edge => edge.UnresolvedTarget?.Description == "NestedConditional");
        Assert.Contains(bundle.Omissions, omission => omission.Reason.Contains("conditional", StringComparison.OrdinalIgnoreCase));
        Assert.All(bundle.Dependencies, edge => Assert.Equal("partial", edge.Completeness));
        Assert.Empty(EvidenceValidator.Validate(bundle));
    }

    [Fact]
    public void Malformed_project_xml_produces_an_explicit_omission()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project><ItemGroup>");
        File.WriteAllText(Path.Combine(root, "Example.cs"), "class Example {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true);

        var bundle = RoslynEvidenceAssembler.Extract(request, ["."], ["architecture"]);

        Assert.Contains(bundle.Omissions, omission => omission.Scope == "Example.csproj" &&
            omission.Reason.Contains("project XML", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("partial", bundle.Completeness);
    }

    [Fact]
    public void Reports_nested_conditional_project_references_as_omitted()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            "<Project><Choose><When Condition=\"true\"><ItemGroup>" +
            "<PackageReference Include=\"Conditional\" /></ItemGroup></When></Choose></Project>");
        File.WriteAllText(Path.Combine(root, "Example.cs"), "class Example {}");

        var result = RoslynSyntaxExtractor.Extract(
            new(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true));

        Assert.Empty(result.Dependencies);
        Assert.Contains(result.Omissions, omission => omission.Reason.Contains("conditional", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Does_not_execute_project_property_functions()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        var marker = Path.Combine(fixture.Root, "must-not-be-created");
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            $"<Project><PropertyGroup><Danger>$([System.IO.File]::WriteAllText('{marker}','bad'))</Danger></PropertyGroup>" +
            "<ItemGroup><PackageReference Include=\"$(Danger)\" /></ItemGroup></Project>");
        File.WriteAllText(Path.Combine(root, "Example.cs"), "class Example {}");

        var result = RoslynSyntaxExtractor.Extract(
            new(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true));

        Assert.False(File.Exists(marker));
        Assert.Empty(result.Dependencies);
        Assert.Contains(result.Omissions, omission => omission.Reason.Contains("nonliteral", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Does_not_resolve_external_entities_or_foreign_project_elements()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        var project = Path.Combine(root, "Example.csproj");
        File.WriteAllText(project, "<!DOCTYPE Project [<!ENTITY x SYSTEM \"file:///outside\">]>" +
            "<Project><ItemGroup><PackageReference Include=\"&x;\" /></ItemGroup></Project>");
        File.WriteAllText(Path.Combine(root, "Example.cs"), "class Example {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true);

        var prohibited = RoslynEvidenceAssembler.Extract(request, ["."], ["architecture"]);
        Assert.Empty(prohibited.Dependencies);
        Assert.Contains(prohibited.Omissions, omission => omission.Reason.Contains("project XML", StringComparison.OrdinalIgnoreCase));

        File.WriteAllText(project, "<Project xmlns:x=\"urn:not-msbuild\"><ItemGroup>" +
            "<x:PackageReference Include=\"NotAReference\" /></ItemGroup></Project>");
        var foreign = RoslynEvidenceAssembler.Extract(request, ["."], ["architecture"]);
        Assert.Empty(foreign.Dependencies);
    }

    [Fact]
    public void Pagination_detects_changed_inputs_and_rejects_escape()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A {}");
        File.WriteAllText(Path.Combine(root, "B.cs"), "class B {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["A.cs", "B.cs"], 0, 1, null, true, true);
        var first = RoslynSyntaxExtractor.Extract(request);
        Assert.Equal(1, first.NextOffset);
        File.AppendAllText(Path.Combine(root, "B.cs"), " ");

        Assert.Throws<InvalidDataException>(() =>
            RoslynSyntaxExtractor.Extract(request with { Offset = 1, ExpectedInputDigest = first.InputDigest }));
        Assert.Throws<InvalidDataException>(() =>
            RoslynSyntaxExtractor.Extract(request with { SourcePaths = ["../outside.cs"] }));
    }

    [Fact]
    public void Pagination_returns_every_selected_source_once_with_a_shared_digest()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A {}");
        File.WriteAllText(Path.Combine(root, "B.cs"), "class B {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["B.cs", "A.cs"], 0, 1, null, true, true);

        var first = RoslynSyntaxExtractor.Extract(request);
        Assert.Equal(1, first.NextOffset);
        var second = RoslynSyntaxExtractor.Extract(request with
        {
            Offset = first.NextOffset ?? throw new InvalidDataException("Expected another page."),
            ExpectedInputDigest = first.InputDigest
        });

        Assert.Equal(first.InputDigest, second.InputDigest);
        Assert.Null(second.NextOffset);
        Assert.Equal(["A", "B"], first.Symbols.Concat(second.Symbols).Select(symbol => symbol.Name));
        Assert.Equal(3, first.Inputs.Count);
        Assert.Equal(first.Inputs, second.Inputs);
    }

    [Fact]
    public void Project_declarations_are_only_emitted_on_the_first_page()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"),
            "<Project><ItemGroup><PackageReference Include=\"Example.Library\" /></ItemGroup></Project>");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A {}");
        File.WriteAllText(Path.Combine(root, "B.cs"), "class B {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["A.cs", "B.cs"], 0, 1, null, true, true);

        var first = RoslynSyntaxExtractor.Extract(request);
        var second = RoslynSyntaxExtractor.Extract(request with { Offset = 1, ExpectedInputDigest = first.InputDigest });

        Assert.Single(first.Dependencies);
        Assert.Empty(second.Dependencies);
    }

    [Fact]
    public void Rejects_a_later_page_without_a_digest_and_a_missing_project()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A {}");
        File.WriteAllText(Path.Combine(root, "B.cs"), "class B {}");
        var request = new SyntaxRequest(root, "missing.csproj", ["A.cs", "B.cs"], 0, 1, null, true, true);

        Assert.Throws<InvalidDataException>(() => RoslynSyntaxExtractor.Extract(request with { Offset = 1 }));
        Assert.Throws<FileNotFoundException>(() => RoslynSyntaxExtractor.Extract(request));
    }

    [Fact]
    public void Assembles_pages_into_partial_neutral_evidence()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A {}");
        File.WriteAllText(Path.Combine(root, "B.cs"), "class B {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["A.cs", "B.cs"], 0, 1, null, true, true);

        var bundle = RoslynEvidenceAssembler.Extract(request, ["."], ["architecture"]);

        Assert.Equal("partial", bundle.Completeness);
        Assert.Contains(bundle.Symbols, x => x.Name == "A");
        Assert.Contains(bundle.Symbols, x => x.Name == "B");
        Assert.Equal(3, bundle.Inputs.Count);
        Assert.Empty(EvidenceValidator.Validate(bundle));
    }

    [Fact]
    public void Cancellation_does_not_produce_evidence()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var request = new SyntaxRequest(root, "missing.csproj", ["missing.cs"], 0, 1, null, true, true);

        Assert.Throws<OperationCanceledException>(() =>
            RoslynEvidenceAssembler.Extract(request, ["."], ["architecture"], cancelled.Token));
    }

    [Fact]
    public void Publication_requires_separate_approval_and_remains_unverifiable()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "Example.cs"), "class Example {}");
        Directory.CreateDirectory(Path.Combine(root, "architecture"));
        var request = new SyntaxRequest(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true);

        Assert.Throws<InvalidOperationException>(() =>
            RoslynEvidenceAssembler.Publish(request, ["."], ["architecture"], false));
        Assert.False(Directory.Exists(Path.Combine(root, "architecture", "generated")));

        var result = RoslynEvidenceAssembler.Publish(request, ["."], ["architecture"], true);

        Assert.Equal("partial", result.Completeness);
        Assert.Equal("Unverifiable", result.Freshness);
        Assert.True(File.Exists(Path.Combine(root, result.ManifestPath.Replace('/', Path.DirectorySeparatorChar))));
    }

    [Fact]
    public void Reports_syntax_errors_and_rejects_excluding_analyzed_files()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        Directory.CreateDirectory(Path.Combine(root, "src"));
        File.WriteAllText(Path.Combine(root, "src", "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "src", "Example.cs"), "class Example {");
        var request = new SyntaxRequest(root, "src/Example.csproj", ["src/Example.cs"], 0, 10, null, true, true);

        var page = RoslynSyntaxExtractor.Extract(request);

        Assert.Contains(page.Omissions, omission => omission.Scope == "src/Example.cs" && omission.Reason.Contains("CS"));
        Assert.Throws<InvalidDataException>(() =>
            RoslynEvidenceAssembler.Extract(request, ["."], ["src"]));
    }

    [Fact]
    public void Malformed_unnamed_declarations_remain_partial_instead_of_failing_conversion()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "Example.cs"), "class {");
        var request = new SyntaxRequest(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true);

        var bundle = RoslynEvidenceAssembler.Extract(request, ["."], ["architecture"]);

        Assert.Equal("partial", bundle.Completeness);
        Assert.Contains(bundle.Omissions, omission => omission.Scope == "Example.cs");
        Assert.Empty(EvidenceValidator.Validate(bundle));
    }

    [Fact]
    public void Declaration_identity_survives_unrelated_whitespace_changes()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        var path = Path.Combine(root, "Example.cs");
        File.WriteAllText(path, "namespace N { class A { void Run(int x) {} } }");
        var request = new SyntaxRequest(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true);
        var first = RoslynSyntaxExtractor.Extract(request);
        File.WriteAllText(path, "\n\nnamespace N { class A { void Run(int x) {} } }");

        var second = RoslynSyntaxExtractor.Extract(request);

        Assert.Equal(first.Symbols.Select(x => x.Key), second.Symbols.Select(x => x.Key));
    }

    [Fact]
    public void Callable_identity_ignores_parameter_names_and_defaults_but_distinguishes_overloads()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        var path = Path.Combine(root, "Example.cs");
        File.WriteAllText(path, "class A { void Run(int x = 1) {} void Run(string x) {} }");
        var request = new SyntaxRequest(root, "Example.csproj", ["Example.cs"], 0, 10, null, true, true);
        var first = RoslynSyntaxExtractor.Extract(request).Symbols.Where(x => x.Name == "Run").Select(x => x.Key).ToArray();
        File.WriteAllText(path, "class A { void Run(int value = 2) {} void Run(string text) {} }");

        var second = RoslynSyntaxExtractor.Extract(request).Symbols.Where(x => x.Name == "Run").Select(x => x.Key).ToArray();

        Assert.Equal(2, first.Distinct().Count());
        Assert.Equal(first, second);
    }

    [Fact]
    public void Reports_semantically_resolved_cross_file_references_without_inventing_missing_targets()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "Example.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(root, "A.cs"), "class A { B value; Unknown missing; }");
        File.WriteAllText(Path.Combine(root, "B.cs"), "class B {}");
        var request = new SyntaxRequest(root, "Example.csproj", ["A.cs", "B.cs"], 0, 1, null, true, true);

        var bundle = RoslynEvidenceAssembler.Extract(request, ["."], ["architecture"]);

        var a = Assert.Single(bundle.Symbols, x => x.Name == "A");
        var b = Assert.Single(bundle.Symbols, x => x.Name == "B");
        Assert.Contains(bundle.Dependencies, edge => edge.SourceId == a.Id && edge.TargetId == b.Id
            && edge.Completeness == "partial");
        Assert.DoesNotContain(bundle.Symbols, x => x.Name == "Unknown");
        Assert.Equal("partial", bundle.Completeness);
    }
}
