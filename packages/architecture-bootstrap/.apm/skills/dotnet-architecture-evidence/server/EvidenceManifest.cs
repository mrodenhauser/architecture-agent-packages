using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ArchitectureBootstrap.Evidence;

public enum EvidenceStatus { Valid, Partial, Invalid, Stale, Unverifiable }

public sealed record EvidenceCheck(EvidenceStatus Status, string Reason);

public sealed record EvidenceManifest(
    string SchemaVersion,
    string BundlePath,
    string BundleSha256,
    IReadOnlyList<string> ScopeRoots,
    IReadOnlyList<string> ExcludedRoots,
    IReadOnlyList<EvidenceInput> Inputs,
    string? DependencyStateSha256)
{
    private const int MaxSnapshotFiles = 100000;
    private const int MaxSnapshotDirectories = 100000;
    private const long MaxSnapshotBytes = 512L * 1024 * 1024;
    internal const int MaxBundleBytes = 64 * 1024 * 1024;

    public static IReadOnlyList<EvidenceInput> CaptureInputs(
        string workspaceRoot, IReadOnlyList<string> scopeRoots, IReadOnlyList<string> excludedRoots,
        CancellationToken cancellationToken = default)
    {
        var root = ValidateRoot(workspaceRoot);
        ValidatePaths("architecture/generated/evidence/bundle.json", scopeRoots, excludedRoots);
        return Snapshot(root, scopeRoots, excludedRoots, cancellationToken);
    }

    public static EvidenceManifest Capture(
        string workspaceRoot,
        string bundlePath,
        IReadOnlyList<string> scopeRoots,
        IReadOnlyList<string> excludedRoots,
        string? dependencyStateSha256,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var root = ValidateRoot(workspaceRoot);
        ValidatePaths(bundlePath, scopeRoots, excludedRoots);
        if (dependencyStateSha256 is not null && !IsDigest(dependencyStateSha256))
            throw new InvalidDataException("Invalid dependency-state digest.");
        var digest = Convert.ToHexString(SHA256.HashData(ReadBounded(Resolve(root, bundlePath), MaxBundleBytes, cancellationToken))).ToLowerInvariant();
        var inputs = Snapshot(root, scopeRoots, excludedRoots, cancellationToken);
        return new("1.0.0", bundlePath, digest, scopeRoots.ToArray(), excludedRoots.ToArray(),
            inputs, dependencyStateSha256);
    }

    public static EvidenceCheck Verify(string workspaceRoot, EvidenceManifest manifest, string? currentDependencyStateSha256,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (manifest.SchemaVersion != "1.0.0" || manifest.ScopeRoots is null ||
                manifest.ExcludedRoots is null || manifest.Inputs is null)
                return new(EvidenceStatus.Invalid, "Unsupported or incomplete manifest.");
            var root = ValidateRoot(workspaceRoot);
            ValidatePaths(manifest.BundlePath, manifest.ScopeRoots, manifest.ExcludedRoots);
            byte[] bundleBytes;
            try
            {
                bundleBytes = ReadBounded(Resolve(root, manifest.BundlePath), MaxBundleBytes, cancellationToken);
            }
            catch (FileNotFoundException)
            {
                return new(EvidenceStatus.Invalid, "Evidence bundle is missing.");
            }
            catch (DirectoryNotFoundException)
            {
                return new(EvidenceStatus.Invalid, "Evidence bundle is missing.");
            }

            var digest = Convert.ToHexString(SHA256.HashData(bundleBytes)).ToLowerInvariant();
            if (!string.Equals(digest, manifest.BundleSha256, StringComparison.OrdinalIgnoreCase))
                return new(EvidenceStatus.Invalid, "Evidence digest does not match the manifest.");
            var bundle = EvidenceValidator.Deserialize(new UTF8Encoding(false, true).GetString(bundleBytes));
            if (!string.Equals(bundle.SchemaVersion, manifest.SchemaVersion, StringComparison.Ordinal))
                return new(EvidenceStatus.Invalid, "Bundle and manifest schema versions differ.");
            if (!bundle.Scope.IncludedRoots.SequenceEqual(manifest.ScopeRoots) ||
                !bundle.Scope.ExcludedRoots.SequenceEqual(manifest.ExcludedRoots))
                return new(EvidenceStatus.Invalid, "Bundle and manifest scopes differ.");
            var inputsByPath = new Dictionary<string, EvidenceInput>(StringComparer.Ordinal);
            foreach (var input in manifest.Inputs)
            {
                if (input is null || !EvidenceValidator.IsRelativePath(input.Path) ||
                    !inputsByPath.TryAdd(input.Path, input))
                    return new(EvidenceStatus.Invalid, "Manifest inputs are invalid or duplicated.");
            }
            if (bundle.Inputs.Count != inputsByPath.Count ||
                bundle.Inputs.Any(input => !inputsByPath.TryGetValue(input.Path, out var recorded) ||
                !string.Equals(input.Sha256, recorded.Sha256, StringComparison.OrdinalIgnoreCase)))
                return new(EvidenceStatus.Invalid, "Bundle inputs do not match the manifest.");
            if (manifest.DependencyStateSha256 is not null && !IsDigest(manifest.DependencyStateSha256))
                return new(EvidenceStatus.Invalid, "Invalid recorded dependency-state digest.");
            IReadOnlyList<EvidenceInput> current;
            try
            {
                current = Snapshot(root, manifest.ScopeRoots, manifest.ExcludedRoots, cancellationToken);
            }
            catch (DirectoryNotFoundException)
            {
                return new(EvidenceStatus.Stale, "An included scope is missing.");
            }

            if (!current.SequenceEqual(manifest.Inputs))
                return new(EvidenceStatus.Stale, "Input content or scope membership changed.");
            if (manifest.DependencyStateSha256 is null || currentDependencyStateSha256 is null)
                return new(EvidenceStatus.Unverifiable, "Dependency state cannot be rechecked.");
            if (!IsDigest(currentDependencyStateSha256))
                return new(EvidenceStatus.Unverifiable, "Current dependency-state digest is invalid.");
            if (!string.Equals(manifest.DependencyStateSha256, currentDependencyStateSha256, StringComparison.OrdinalIgnoreCase))
                return new(EvidenceStatus.Stale, "Dependency state changed.");
            return bundle.Completeness == "partial"
                ? new(EvidenceStatus.Partial, "Recorded content is current, but analysis has omissions.")
                : new(EvidenceStatus.Valid, "Recorded content and scope match.");
        }
        catch (InvalidDataException ex)
        {
            return new(EvidenceStatus.Invalid, ex.Message);
        }
        catch (JsonException ex)
        {
            return new(EvidenceStatus.Invalid, ex.Message);
        }
        catch (DecoderFallbackException ex)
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

    private static void ValidatePaths(string bundlePath, IReadOnlyList<string> scopeRoots, IReadOnlyList<string> excludedRoots)
    {
        if (scopeRoots is null || excludedRoots is null ||
            !EvidenceValidator.IsRelativePath(bundlePath) || scopeRoots.Count == 0 ||
            scopeRoots.Concat(excludedRoots).Any(path => !EvidenceValidator.IsRelativePath(path, allowRoot: true)))
            throw new InvalidDataException("Manifest contains an invalid workspace-relative path.");
    }

    private static string ValidateRoot(string workspaceRoot)
    {
        if (!Path.IsPathFullyQualified(workspaceRoot))
            throw new InvalidDataException("Workspace root must be absolute.");
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(workspaceRoot));
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Workspace root is a symbolic link or junction.");
        return root;
    }

    private static string Resolve(string root, string relative)
    {
        if (!EvidenceValidator.IsRelativePath(relative, allowRoot: true))
            throw new InvalidDataException("Path escapes the workspace.");
        if (relative == ".") return root;
        var current = root;
        foreach (var segment in relative.Replace('\\', '/').Split('/'))
        {
            current = Path.Combine(current, segment);
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException($"Symbolic link or junction is unverifiable: {relative}");
        }
        return current;
    }

    private static IReadOnlyList<EvidenceInput> Snapshot(
        string root, IReadOnlyList<string> scopeRoots, IReadOnlyList<string> excludedRoots,
        CancellationToken cancellationToken = default)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var inputs = new Dictionary<string, EvidenceInput>(comparer);
        var visitedDirectories = new HashSet<string>(comparer);
        var pendingDirectories = new Stack<string>();
        var exclusions = excludedRoots.Select(x => x.Replace('\\', '/')).ToArray();
        long totalBytes = 0;
        var buffer = new byte[81920];

        bool IsExcluded(string path) => exclusions.Any(exclusion =>
            exclusion == "." || path.Equals(exclusion, comparison) || path.StartsWith(exclusion + "/", comparison));

        void EnqueueDirectory(string directory)
        {
            if (!visitedDirectories.Add(directory)) return;
            if (visitedDirectories.Count > MaxSnapshotDirectories)
                throw new IOException("Scope snapshot exceeded the directory-count limit.");
            pendingDirectories.Push(directory);
        }

        foreach (var scope in scopeRoots)
        {
            var normalized = scope.Replace('\\', '/');
            if (!IsExcluded(normalized))
                EnqueueDirectory(Resolve(root, scope));
        }

        while (pendingDirectories.TryPop(out var directory))
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var item in Directory.EnumerateFileSystemEntries(directory))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var relative = Path.GetRelativePath(root, item).Replace('\\', '/');
                if (IsExcluded(relative)) continue;
                var attributes = File.GetAttributes(item);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException($"Symbolic link or junction is unverifiable: {relative}");
                if ((attributes & FileAttributes.Directory) != 0)
                    EnqueueDirectory(item);
                else
                {
                    if (inputs.ContainsKey(relative)) continue;
                    if (inputs.Count >= MaxSnapshotFiles)
                        throw new IOException("Scope snapshot exceeded the file-count limit.");
                    using var stream = File.OpenRead(item);
                    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    int count;
                    while ((count = stream.Read(buffer, 0, buffer.Length)) != 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        totalBytes += count;
                        if (totalBytes > MaxSnapshotBytes)
                            throw new IOException("Scope snapshot exceeded the 512 MiB limit.");
                        hash.AppendData(buffer, 0, count);
                    }
                    inputs.Add(relative, new(relative, Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant()));
                }
            }
        }

        return inputs.Values.OrderBy(x => x.Path, StringComparer.Ordinal).ToArray();
    }

    internal static byte[] ReadBounded(string path, int limit, CancellationToken cancellationToken = default)
    {
        using var stream = File.OpenRead(path);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int count;
        while ((count = stream.Read(chunk, 0, chunk.Length)) != 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (buffer.Length + count > limit)
                throw new InvalidDataException($"File exceeds the {limit}-byte limit: {path}");
            buffer.Write(chunk, 0, count);
        }
        return buffer.ToArray();
    }

    private static bool IsDigest(string value) => Regex.IsMatch(value, "^[a-fA-F0-9]{64}$");
}
