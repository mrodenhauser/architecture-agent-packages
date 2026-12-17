using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ArchitectureBootstrap.Evidence;

public sealed record EvidencePointer(string SchemaVersion, string ManifestPath, string ManifestSha256);
public sealed record PublishedEvidence(string ManifestPath, string BundlePath);
public enum EvidencePublicationStage { GenerationStaged }

public static class EvidencePublisher
{
    private const string EvidenceRoot = "architecture/generated/evidence";
    private const string PointerPath = EvidenceRoot + "/current.json";
    private const int MaxManifestBytes = 32 * 1024 * 1024;
    private const int MaxPointerBytes = 64 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static PublishedEvidence Publish(string workspaceRoot, EvidenceBundle bundle,
        string? dependencyStateSha256, CancellationToken cancellationToken = default,
        IProgress<EvidencePublicationStage>? progress = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = Root(workspaceRoot);
        var bundleBytes = Utf8.GetBytes(EvidenceValidator.Serialize(bundle));
        if (bundleBytes.Length > EvidenceManifest.MaxBundleBytes)
            throw new InvalidDataException("Evidence bundle exceeds the 64 MiB limit.");
        if (!bundle.Scope.ExcludedRoots.Any(ExcludesEvidence))
            throw new InvalidDataException("The generated evidence directory must be excluded from input scope.");

        EnsureDirectory(root, "architecture", create: false);
        EnsureDirectory(root, "architecture/generated", create: true);
        EnsureDirectory(root, EvidenceRoot, create: true);
        EnsureDirectory(root, EvidenceRoot + "/versions", create: true);
        var lockPath = Path.Combine(root, EvidenceRoot.Replace('/', Path.DirectorySeparatorChar), ".publish.lock");
        using var publishLock = new FileStream(lockPath, new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.DeleteOnClose
        });
        cancellationToken.ThrowIfCancellationRequested();
        var pointerFile = Path.Combine(root, PointerPath.Replace('/', Path.DirectorySeparatorChar));
        byte[]? previousPointer = null;
        byte[]? previousBundleBytes = null;
        PublishedEvidence? previousEvidence = null;
        if (File.Exists(pointerFile))
        {
            previousPointer = ReadSafe(root, PointerPath);
            var (previous, previousManifest) = LoadCurrent(root, previousPointer);
            previousEvidence = previous;
            previousBundleBytes = ReadSafe(root, previous.BundlePath);
            if (!Digest(previousBundleBytes).Equals(previousManifest.BundleSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Current evidence was edited; publication requires user resolution.");
            EvidenceValidator.Deserialize(Utf8.GetString(previousBundleBytes));
            var previousCheck = EvidenceManifest.Verify(root, previousManifest, previousManifest.DependencyStateSha256, cancellationToken);
            if (previousCheck.Status == EvidenceStatus.Invalid)
                throw new InvalidDataException($"Current evidence metadata is invalid: {previousCheck.Reason}");
        }

        var generation = Guid.NewGuid().ToString("N");
        var versionPath = $"{EvidenceRoot}/versions/{generation}";
        EnsureDirectory(root, versionPath, create: true);
        var bundlePath = $"{versionPath}/bundle.json";
        var manifestPath = $"{versionPath}/manifest.json";
        WriteNew(root, bundlePath, bundleBytes);
        var manifest = EvidenceManifest.Capture(root, bundlePath, bundle.Scope.IncludedRoots,
            bundle.Scope.ExcludedRoots, dependencyStateSha256, cancellationToken);
        var check = EvidenceManifest.Verify(root, manifest, dependencyStateSha256, cancellationToken);
        if (check.Status is EvidenceStatus.Invalid or EvidenceStatus.Stale ||
            check.Status == EvidenceStatus.Unverifiable && dependencyStateSha256 is not null)
            throw new InvalidDataException($"Cannot publish evidence: {check.Reason}");
        var rechecked = EvidenceManifest.Capture(root, bundlePath, bundle.Scope.IncludedRoots,
            bundle.Scope.ExcludedRoots, dependencyStateSha256, cancellationToken);
        if (!manifest.Inputs.SequenceEqual(rechecked.Inputs))
            throw new InvalidDataException("Inputs changed during evidence publication.");
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, JsonOptions);
        if (manifestBytes.Length > MaxManifestBytes)
            throw new InvalidDataException("Evidence manifest exceeds the 32 MiB limit.");
        WriteNew(root, manifestPath, manifestBytes);
        progress?.Report(EvidencePublicationStage.GenerationStaged);
        cancellationToken.ThrowIfCancellationRequested();
        var finalSnapshot = EvidenceManifest.Capture(root, bundlePath, bundle.Scope.IncludedRoots,
            bundle.Scope.ExcludedRoots, dependencyStateSha256, cancellationToken);
        if (!manifest.Inputs.SequenceEqual(finalSnapshot.Inputs))
            throw new InvalidDataException("Inputs changed during evidence publication.");
        var pointer = new EvidencePointer("1.0.0", manifestPath, Digest(manifestBytes));
        var tempPath = $"{EvidenceRoot}/.current-{generation}.tmp";
        var tempFile = Path.Combine(root, tempPath.Replace('/', Path.DirectorySeparatorChar));
        WriteNew(root, tempPath, JsonSerializer.SerializeToUtf8Bytes(pointer, JsonOptions));
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (previousPointer is null)
                File.Move(tempFile, pointerFile, overwrite: false);
            else
            {
                if (!previousPointer.AsSpan().SequenceEqual(ReadSafe(root, PointerPath)))
                    throw new InvalidDataException("Current evidence pointer changed during publication.");
                LoadCurrent(root, previousPointer);
                if (!previousBundleBytes!.AsSpan().SequenceEqual(ReadSafe(root, previousEvidence!.BundlePath)))
                    throw new InvalidDataException("Current evidence changed during publication.");
                File.Move(tempFile, pointerFile, overwrite: true);
            }
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
        return new(manifestPath, bundlePath);
    }

    public static PublishedEvidence ReadCurrent(string workspaceRoot) => LoadCurrent(Root(workspaceRoot)).Published;

    public static EvidenceCheck VerifyCurrent(string workspaceRoot, string? dependencyStateSha256)
    {
        try
        {
            var root = Root(workspaceRoot);
            var (_, manifest) = LoadCurrent(root);
            return EvidenceManifest.Verify(root, manifest, dependencyStateSha256);
        }
        catch (FileNotFoundException)
        {
            return new(EvidenceStatus.Invalid, "Current evidence or its manifest is missing.");
        }
        catch (DirectoryNotFoundException)
        {
            return new(EvidenceStatus.Invalid, "Current evidence or its manifest is missing.");
        }
        catch (InvalidDataException ex)
        {
            return new(EvidenceStatus.Invalid, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return new(EvidenceStatus.Unverifiable, ex.Message);
        }
        catch (IOException ex)
        {
            return new(EvidenceStatus.Unverifiable, ex.Message);
        }
    }

    private static (PublishedEvidence Published, EvidenceManifest Manifest) LoadCurrent(string root, byte[]? pointerBytes = null)
    {
        try
        {
            var pointer = JsonSerializer.Deserialize<EvidencePointer>(pointerBytes ?? ReadSafe(root, PointerPath), JsonOptions)
                ?? throw new InvalidDataException("Current evidence pointer is empty.");
            if (pointer.SchemaVersion != "1.0.0" || !IsGenerationPath(pointer.ManifestPath, "manifest.json"))
                throw new InvalidDataException("Current evidence pointer is not recognized.");
            var manifestBytes = ReadSafe(root, pointer.ManifestPath);
            if (!Digest(manifestBytes).Equals(pointer.ManifestSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Current evidence manifest was edited.");
            var manifest = JsonSerializer.Deserialize<EvidenceManifest>(manifestBytes, JsonOptions)
                ?? throw new InvalidDataException("Current evidence manifest is empty.");
            var expectedBundle = pointer.ManifestPath[..^"manifest.json".Length] + "bundle.json";
            if (manifest.SchemaVersion != "1.0.0" || manifest.BundlePath != expectedBundle)
                throw new InvalidDataException("Current evidence manifest is not recognized.");
            return (new(pointer.ManifestPath, manifest.BundlePath), manifest);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Current evidence metadata is invalid.", ex);
        }
    }

    private static bool ExcludesEvidence(string path)
    {
        var normalized = path.Replace('\\', '/');
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return normalized == "." || EvidenceRoot.Equals(normalized, comparison) ||
            EvidenceRoot.StartsWith(normalized + "/", comparison);
    }

    private static bool IsGenerationPath(string? path, string file)
    {
        if (path is null || !EvidenceValidator.IsRelativePath(path)) return false;
        var parts = path.Split('/');
        return parts.Length == 6 && string.Join("/", parts.Take(4)) == EvidenceRoot + "/versions" &&
            Guid.TryParseExact(parts[4], "N", out _) && parts[5] == file;
    }

    private static string Root(string workspaceRoot)
    {
        if (!Path.IsPathFullyQualified(workspaceRoot))
            throw new InvalidDataException("Workspace root must be absolute.");
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(workspaceRoot));
        if ((File.GetAttributes(root) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
            throw new IOException("Workspace root is not a physical directory.");
        return root;
    }

    private static void EnsureDirectory(string root, string relative, bool create)
    {
        var current = root;
        foreach (var segment in relative.Split('/'))
        {
            current = Path.Combine(current, segment);
            if (!Directory.Exists(current) && create) Directory.CreateDirectory(current);
            var attributes = File.GetAttributes(current);
            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
                throw new IOException($"Directory is not a physical directory: {relative}");
        }
    }

    private static byte[] ReadSafe(string root, string relative)
    {
        if (!EvidenceValidator.IsRelativePath(relative))
            throw new InvalidDataException("Path escapes the workspace.");
        var parts = relative.Split('/');
        EnsureDirectory(root, string.Join("/", parts.SkipLast(1)), create: false);
        var path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException($"File is a symbolic link or junction: {relative}");
        var limit = relative == PointerPath ? MaxPointerBytes :
            relative.EndsWith("/manifest.json", StringComparison.Ordinal) ? MaxManifestBytes :
            EvidenceManifest.MaxBundleBytes;
        return EvidenceManifest.ReadBounded(path, limit);
    }

    private static void WriteNew(string root, string relative, byte[] bytes)
    {
        var parts = relative.Split('/');
        EnsureDirectory(root, string.Join("/", parts.SkipLast(1)), create: false);
        var path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static string Digest(byte[] bytes) =>
        System.Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}
