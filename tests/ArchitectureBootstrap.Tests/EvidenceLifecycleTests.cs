using System.Security.Cryptography;

namespace ArchitectureBootstrap.Tests;

public sealed class EvidenceLifecycleTests
{
    private static readonly string DependencyDigest = new('b', 64);

    [Fact]
    public void Detects_changed_and_new_workspace_inputs()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "original");
        var generated = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated")).FullName;
        var bundle = Path.Combine(generated, "bundle.json");
        var content = BundleFor(root);
        File.WriteAllText(bundle, content);

        var manifest = EvidenceManifest.Capture(root, "architecture/generated/bundle.json", ["."], ["architecture"], DependencyDigest);
        Assert.Equal(EvidenceStatus.Valid, EvidenceManifest.Verify(root, manifest, DependencyDigest).Status);

        File.WriteAllText(Path.Combine(root, "source.cs"), "changed");
        Assert.Equal(EvidenceStatus.Stale, EvidenceManifest.Verify(root, manifest, DependencyDigest).Status);
        File.WriteAllText(Path.Combine(root, "source.cs"), "original");
        File.WriteAllText(Path.Combine(root, "new.cs"), "added");
        Assert.Equal(EvidenceStatus.Stale, EvidenceManifest.Verify(root, manifest, DependencyDigest).Status);
    }

    [Fact]
    public void Captures_nested_and_overlapping_scopes_without_excluded_files_or_duplicates()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        Directory.CreateDirectory(Path.Combine(root, "src", "nested"));
        Directory.CreateDirectory(Path.Combine(root, "src", "ignored"));
        File.WriteAllText(Path.Combine(root, "src", "A.cs"), "a");
        File.WriteAllText(Path.Combine(root, "src", "nested", "B.cs"), "b");
        File.WriteAllText(Path.Combine(root, "src", "ignored", "C.cs"), "c");

        var inputs = EvidenceManifest.CaptureInputs(root, ["src", "src/nested"], ["src/ignored"]);

        Assert.Equal(["src/A.cs", "src/nested/B.cs"], inputs.Select(input => input.Path));
    }

    [Fact]
    public void Rejects_bundle_that_omits_a_recorded_scope_input()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        File.WriteAllText(Path.Combine(root, "second.cs"), "another source");
        var generated = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated")).FullName;
        File.WriteAllText(Path.Combine(generated, "bundle.json"), BundleFor(root));
        var manifest = EvidenceManifest.Capture(root, "architecture/generated/bundle.json", ["."], ["architecture"], DependencyDigest);

        Assert.Equal(EvidenceStatus.Invalid, EvidenceManifest.Verify(root, manifest, DependencyDigest).Status);
    }

    [Fact]
    public void Detects_an_edited_bundle_and_missing_input()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        var source = Path.Combine(root, "source.cs");
        File.WriteAllText(source, "source");
        var generated = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated")).FullName;
        var bundle = Path.Combine(generated, "bundle.json");
        var content = BundleFor(root);
        File.WriteAllText(bundle, content);
        var manifest = EvidenceManifest.Capture(root, "architecture/generated/bundle.json", ["."], ["architecture"], DependencyDigest);

        File.WriteAllText(bundle, "{\"edited\":true}");
        Assert.Equal(EvidenceStatus.Invalid, EvidenceManifest.Verify(root, manifest, DependencyDigest).Status);
        File.WriteAllText(bundle, content);
        File.Delete(source);
        Assert.Equal(EvidenceStatus.Stale, EvidenceManifest.Verify(root, manifest, DependencyDigest).Status);
    }

    [Fact]
    public void Reports_unverifiable_dependency_state()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        var generated = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated")).FullName;
        File.WriteAllText(Path.Combine(generated, "bundle.json"), BundleFor(root));
        var manifest = EvidenceManifest.Capture(root, "architecture/generated/bundle.json", ["."], ["architecture"], null);

        Assert.Equal(EvidenceStatus.Unverifiable, EvidenceManifest.Verify(root, manifest, null).Status);
    }

    [Fact]
    public void Changed_inputs_are_stale_even_when_dependency_state_is_unavailable()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        var source = Path.Combine(root, "source.cs");
        File.WriteAllText(source, "source");
        var generated = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated")).FullName;
        File.WriteAllText(Path.Combine(generated, "bundle.json"), BundleFor(root));
        var manifest = EvidenceManifest.Capture(root, "architecture/generated/bundle.json", ["."], ["architecture"], null);
        File.WriteAllText(source, "changed");

        Assert.Equal(EvidenceStatus.Stale, EvidenceManifest.Verify(root, manifest, null).Status);
    }

    [Fact]
    public void Invalid_recorded_dependency_digest_is_not_masked_by_unavailable_current_state()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        var generated = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated")).FullName;
        File.WriteAllText(Path.Combine(generated, "bundle.json"), BundleFor(root));
        var manifest = EvidenceManifest.Capture(root, "architecture/generated/bundle.json", ["."], ["architecture"], null)
            with { DependencyStateSha256 = "not-a-digest" };

        Assert.Equal(EvidenceStatus.Invalid, EvidenceManifest.Verify(root, manifest, null).Status);
    }

    [Fact]
    public void Changed_dependency_state_makes_evidence_stale()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        var generated = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated")).FullName;
        File.WriteAllText(Path.Combine(generated, "bundle.json"), BundleFor(root));
        var manifest = EvidenceManifest.Capture(root, "architecture/generated/bundle.json", ["."], ["architecture"], DependencyDigest);

        Assert.Equal(EvidenceStatus.Stale, EvidenceManifest.Verify(root, manifest, new string('c', 64)).Status);
    }

    [Fact]
    public void Fresh_partial_evidence_is_not_reported_as_complete()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        var generated = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated")).FullName;
        var original = EvidenceValidator.Deserialize(BundleFor(root));
        var partial = original with { Completeness = "partial", Omissions = [new(".", "Unresolved dependency")] };
        File.WriteAllText(Path.Combine(generated, "bundle.json"), EvidenceValidator.Serialize(partial));
        var manifest = EvidenceManifest.Capture(root, "architecture/generated/bundle.json", ["."], ["architecture"], DependencyDigest);

        Assert.Equal(EvidenceStatus.Partial, EvidenceManifest.Verify(root, manifest, DependencyDigest).Status);
    }

    [Fact]
    public void Rejects_an_escaping_bundle_path()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        Assert.Throws<InvalidDataException>(() =>
            EvidenceManifest.Capture(root, "../outside.json", ["."], [], DependencyDigest));
    }

    [Fact]
    public void Publication_preserves_edited_current_evidence()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        Directory.CreateDirectory(Path.Combine(root, "architecture"));
        var bundle = EvidenceValidator.Deserialize(BundleFor(root));

        var first = EvidencePublisher.Publish(root, bundle, DependencyDigest);
        File.AppendAllText(Path.Combine(root, first.BundlePath.Replace('/', Path.DirectorySeparatorChar)), "edited");

        Assert.Throws<InvalidDataException>(() => EvidencePublisher.Publish(root, bundle, DependencyDigest));
        Assert.Equal(first.ManifestPath, EvidencePublisher.ReadCurrent(root).ManifestPath);
    }

    [Fact]
    public void Current_generation_reports_missing_and_modified_manifest()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        Directory.CreateDirectory(Path.Combine(root, "architecture"));
        Assert.Equal(EvidenceStatus.Invalid, EvidencePublisher.VerifyCurrent(root, DependencyDigest).Status);
        var first = EvidencePublisher.Publish(root, EvidenceValidator.Deserialize(BundleFor(root)), DependencyDigest);
        Assert.Equal(EvidenceStatus.Valid, EvidencePublisher.VerifyCurrent(root, DependencyDigest).Status);

        File.AppendAllText(Path.Combine(root, first.ManifestPath.Replace('/', Path.DirectorySeparatorChar)), "edited");

        Assert.Equal(EvidenceStatus.Invalid, EvidencePublisher.VerifyCurrent(root, DependencyDigest).Status);
        Assert.Throws<InvalidDataException>(() =>
            EvidencePublisher.Publish(root, EvidenceValidator.Deserialize(BundleFor(root)), DependencyDigest));
    }

    [Fact]
    public void Missing_manifest_is_invalid_and_does_not_replace_the_current_pointer()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        Directory.CreateDirectory(Path.Combine(root, "architecture"));
        var bundle = EvidenceValidator.Deserialize(BundleFor(root));
        var first = EvidencePublisher.Publish(root, bundle, DependencyDigest);
        var pointer = Path.Combine(root, "architecture", "generated", "evidence", "current.json");
        var originalPointer = File.ReadAllText(pointer);
        File.Delete(Path.Combine(root, first.ManifestPath.Replace('/', Path.DirectorySeparatorChar)));

        Assert.Equal(EvidenceStatus.Invalid, EvidencePublisher.VerifyCurrent(root, DependencyDigest).Status);
        Assert.ThrowsAny<IOException>(() => EvidencePublisher.Publish(root, bundle, DependencyDigest));
        Assert.Equal(originalPointer, File.ReadAllText(pointer));
    }

    [Fact]
    public void Cancelled_publication_leaves_the_previous_generation_current()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        Directory.CreateDirectory(Path.Combine(root, "architecture"));
        var bundle = EvidenceValidator.Deserialize(BundleFor(root));
        var first = EvidencePublisher.Publish(root, bundle, DependencyDigest);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            EvidencePublisher.Publish(root, bundle, DependencyDigest, cancelled.Token));
        Assert.Equal(first.ManifestPath, EvidencePublisher.ReadCurrent(root).ManifestPath);
    }

    [Fact]
    public void Cancellation_after_staging_preserves_the_previous_generation()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        Directory.CreateDirectory(Path.Combine(root, "architecture"));
        var bundle = EvidenceValidator.Deserialize(BundleFor(root));
        var first = EvidencePublisher.Publish(root, bundle, DependencyDigest);
        using var cancellation = new CancellationTokenSource();
        var progress = new InlineProgress<EvidencePublicationStage>(stage =>
        {
            if (stage == EvidencePublicationStage.GenerationStaged) cancellation.Cancel();
        });

        Assert.Throws<OperationCanceledException>(() =>
            EvidencePublisher.Publish(root, bundle, DependencyDigest, cancellation.Token, progress));

        Assert.Equal(first.ManifestPath, EvidencePublisher.ReadCurrent(root).ManifestPath);
        Assert.Equal(EvidenceStatus.Valid, EvidencePublisher.VerifyCurrent(root, DependencyDigest).Status);
    }

    [Fact]
    public void Input_change_after_staging_does_not_replace_current_evidence()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        var source = Path.Combine(root, "source.cs");
        File.WriteAllText(source, "source");
        Directory.CreateDirectory(Path.Combine(root, "architecture"));
        var bundle = EvidenceValidator.Deserialize(BundleFor(root));
        var first = EvidencePublisher.Publish(root, bundle, DependencyDigest);
        var progress = new InlineProgress<EvidencePublicationStage>(stage =>
        {
            if (stage == EvidencePublicationStage.GenerationStaged) File.WriteAllText(source, "changed");
        });

        Assert.Throws<InvalidDataException>(() =>
            EvidencePublisher.Publish(root, bundle, DependencyDigest, progress: progress));
        Assert.Equal(first.ManifestPath, EvidencePublisher.ReadCurrent(root).ManifestPath);
    }

    [Fact]
    public void Publication_rejects_an_existing_unrecognized_pointer()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        File.WriteAllText(Path.Combine(root, "source.cs"), "source");
        var directory = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated", "evidence"));
        var pointer = Path.Combine(directory.FullName, "current.json");
        File.WriteAllText(pointer, "user-owned");

        Assert.Throws<InvalidDataException>(() =>
            EvidencePublisher.Publish(root, EvidenceValidator.Deserialize(BundleFor(root)), DependencyDigest));
        Assert.Equal("user-owned", File.ReadAllText(pointer));
    }

    [Fact]
    public void Oversized_pointer_is_invalid_and_preserved()
    {
        using var fixture = new WorkspaceFixture();
        var root = fixture.CreateWorkspace("repo");
        var directory = Directory.CreateDirectory(Path.Combine(root, "architecture", "generated", "evidence"));
        var pointer = Path.Combine(directory.FullName, "current.json");
        File.WriteAllText(pointer, new string('x', 70 * 1024));

        Assert.Equal(EvidenceStatus.Invalid, EvidencePublisher.VerifyCurrent(root, null).Status);
        Assert.Equal(70 * 1024, new FileInfo(pointer).Length);
    }

    private static string BundleFor(string root)
    {
        using var stream = File.OpenRead(Path.Combine(root, "source.cs"));
        var digest = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        var bundle = EvidenceConformanceTests.ValidBundle() with
        {
            Scope = new(["."], ["architecture"], ["u1"]),
            Inputs = [new("source.cs", digest)]
        };
        return EvidenceValidator.Serialize(bundle);
    }

    private sealed class InlineProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
