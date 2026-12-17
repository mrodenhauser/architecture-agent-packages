using System.Text.Json;
using System.Text.RegularExpressions;

namespace ArchitectureBootstrap.Evidence;

public sealed record EvidenceCitation(string Path, int? Line);
public sealed record EvidenceInput(string Path, string Sha256);
public sealed record EvidenceScope(IReadOnlyList<string> IncludedRoots, IReadOnlyList<string> ExcludedRoots, IReadOnlyList<string> BuildUnitIds);
public sealed record EvidenceProducer(string Adapter, string AdapterVersion, string Analyzer, string AnalyzerVersion, bool Verified);
public sealed record EvidenceBuildUnit(string Id, string Name, IReadOnlyList<EvidenceCitation> Citations);
public sealed record EvidenceArtifact(string Id, string Name, string BuildUnitId, IReadOnlyList<EvidenceCitation> Citations);
public sealed record EvidenceModule(string Id, string Name, string OwnerId, IReadOnlyList<EvidenceCitation> Citations);
public sealed record EvidenceSymbol(string Id, string Name, string Kind, string OwnerId, IReadOnlyList<EvidenceCitation> Citations);
public sealed record EvidenceUnresolvedTarget(string Description, string Diagnostic);
public sealed record EvidenceDependency(string Id, string SourceId, string? TargetId, EvidenceUnresolvedTarget? UnresolvedTarget, string Kind, IReadOnlyList<EvidenceCitation> Citations, string Completeness);
public sealed record EvidenceOmission(string Scope, string Reason);
public sealed record EvidenceBundle(
    string SchemaVersion,
    EvidenceScope Scope,
    EvidenceProducer Producer,
    IReadOnlyList<EvidenceInput> Inputs,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<EvidenceBuildUnit> BuildUnits,
    IReadOnlyList<EvidenceArtifact> Artifacts,
    IReadOnlyList<EvidenceModule> Modules,
    IReadOnlyList<EvidenceSymbol> Symbols,
    IReadOnlyList<EvidenceDependency> Dependencies,
    IReadOnlyList<EvidenceOmission> Omissions,
    string Completeness);

public static class EvidenceValidator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> SymbolKinds = new(StringComparer.Ordinal)
        { "container", "type", "callable", "data", "event", "other" };
    private static readonly HashSet<string> DependencyKinds = new(StringComparer.Ordinal)
        { "reference", "call", "inheritance", "implementation", "containment", "other" };

    public static bool IsSymbolKind(string? kind) => kind is not null && SymbolKinds.Contains(kind);
    public static bool IsDependencyKind(string? kind) => kind is not null && DependencyKinds.Contains(kind);

    public static string Serialize(EvidenceBundle bundle)
    {
        ThrowIfInvalid(bundle);
        return JsonSerializer.Serialize(bundle, JsonOptions);
    }

    public static EvidenceBundle Deserialize(string json)
    {
        var bundle = JsonSerializer.Deserialize<EvidenceBundle>(json, JsonOptions)
            ?? throw new InvalidDataException("Evidence bundle is null.");
        ThrowIfInvalid(bundle);
        return bundle;
    }

    public static IReadOnlyList<string> Validate(EvidenceBundle bundle)
    {
        ArgumentNullException.ThrowIfNull(bundle);
        var errors = new List<string>();
        if (!Version.TryParse(bundle.SchemaVersion, out var version) || version.Major != 1)
            errors.Add("Unsupported schemaVersion.");
        if (bundle.Scope is null || bundle.Producer is null || bundle.Inputs is null ||
            bundle.BuildUnits is null || bundle.Artifacts is null || bundle.Modules is null ||
            bundle.Symbols is null || bundle.Dependencies is null || bundle.Omissions is null)
        {
            errors.Add("A required bundle field is missing.");
            return errors;
        }

        if (bundle.Scope.IncludedRoots is null || bundle.Scope.ExcludedRoots is null || bundle.Scope.BuildUnitIds is null)
        {
            errors.Add("Required scope fields are missing.");
            return errors;
        }

        if (bundle.Scope.IncludedRoots.Count == 0 ||
            bundle.Scope.IncludedRoots.Concat(bundle.Scope.ExcludedRoots).Any(path => !IsRelativePath(path, allowRoot: true)))
            errors.Add("Invalid scope paths.");
        if (string.IsNullOrWhiteSpace(bundle.Producer.Adapter) || string.IsNullOrWhiteSpace(bundle.Producer.AdapterVersion) ||
            string.IsNullOrWhiteSpace(bundle.Producer.Analyzer) || string.IsNullOrWhiteSpace(bundle.Producer.AnalyzerVersion))
            errors.Add("Incomplete producer.");
        if (!bundle.Producer.Verified)
            errors.Add("The evidence producer is not verified.");
        if (bundle.GeneratedAt == default || bundle.GeneratedAt.Offset != TimeSpan.Zero)
            errors.Add("generatedAt must be a UTC timestamp.");
        if (bundle.Completeness is not ("complete" or "partial"))
            errors.Add("A bundle must have complete or partial completeness; failed analysis is not a bundle.");
        if (bundle.Completeness == "partial" && bundle.Omissions.Count == 0)
            errors.Add("Partial evidence must record omissions.");
        if (bundle.Completeness == "complete" && bundle.Omissions.Count != 0)
            errors.Add("Complete evidence must not have omissions.");
        if (bundle.BuildUnits.Count == 0)
            errors.Add("A successful bundle requires an analyzed build unit.");
        if (bundle.BuildUnits.Any(x => x is null) || bundle.Artifacts.Any(x => x is null) ||
            bundle.Modules.Any(x => x is null) || bundle.Symbols.Any(x => x is null) ||
            bundle.Dependencies.Any(x => x is null) || bundle.Omissions.Any(x => x is null))
        {
            errors.Add("A bundle collection contains a null record.");
            return errors;
        }

        var pathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var inputPaths = new HashSet<string>(pathComparer);
        bool Within(string path, string? root)
        {
            if (string.IsNullOrWhiteSpace(root)) return false;
            path = path.Replace('\\', '/');
            root = root.Replace('\\', '/');
            return root == "." || path.Equals(root, pathComparison) || path.StartsWith(root + "/", pathComparison);
        }

        foreach (var input in bundle.Inputs)
        {
            if (input is null || !IsRelativePath(input.Path) ||
                !Regex.IsMatch(input.Sha256 ?? "", "^[a-fA-F0-9]{64}$") ||
                !inputPaths.Add(input.Path.Replace('\\', '/')))
            {
                errors.Add("Invalid or duplicate inputs.");
                continue;
            }
            if (!bundle.Scope.IncludedRoots.Any(root => Within(input.Path, root)) ||
                bundle.Scope.ExcludedRoots.Any(root => Within(input.Path, root)))
                errors.Add("An input is outside the included scope or inside an exclusion.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        void CheckRecord(string id, string name, IReadOnlyList<EvidenceCitation> citations)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                errors.Add("Missing or duplicate entity ID.");
            if (string.IsNullOrWhiteSpace(name))
                errors.Add("An entity name or kind is missing.");
            if (citations is null || citations.Count == 0 ||
                citations.Any(c => c is null || !IsRelativePath(c.Path) || c.Line is <= 0 ||
                    !inputPaths.Contains(c.Path.Replace('\\', '/'))))
                errors.Add("An entity has invalid citations.");
        }

        foreach (var item in bundle.BuildUnits) CheckRecord(item.Id, item.Name, item.Citations);
        foreach (var item in bundle.Artifacts) CheckRecord(item.Id, item.Name, item.Citations);
        foreach (var item in bundle.Modules) CheckRecord(item.Id, item.Name, item.Citations);
        foreach (var item in bundle.Symbols) CheckRecord(item.Id, item.Name, item.Citations);
        var entityIds = new HashSet<string>(ids, StringComparer.Ordinal);
        foreach (var item in bundle.Dependencies) CheckRecord(item.Id, item.Kind, item.Citations);

        var unitIds = bundle.BuildUnits.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        var ownerIds = bundle.Artifacts.Select(x => x.Id).Concat(unitIds).ToHashSet(StringComparer.Ordinal);
        if (bundle.Scope.BuildUnitIds.Any(id => !unitIds.Contains(id)) ||
            bundle.Scope.BuildUnitIds.Distinct(StringComparer.Ordinal).Count() != bundle.Scope.BuildUnitIds.Count ||
            bundle.Scope.BuildUnitIds.Count != unitIds.Count)
            errors.Add("Invalid scope build-unit references.");
        foreach (var item in bundle.Artifacts)
            if (!unitIds.Contains(item.BuildUnitId)) errors.Add("Invalid artifact buildUnitId.");
        foreach (var item in bundle.Modules)
            if (!ownerIds.Contains(item.OwnerId)) errors.Add("Invalid module ownerId.");
        foreach (var item in bundle.Symbols)
        {
            if (!entityIds.Contains(item.OwnerId) || item.OwnerId == item.Id) errors.Add("Invalid symbol ownerId.");
            if (!IsSymbolKind(item.Kind)) errors.Add("Unsupported symbol kind.");
        }
        foreach (var item in bundle.Dependencies)
        {
            if (!IsDependencyKind(item.Kind)) errors.Add("Unsupported dependency kind.");
            if (!entityIds.Contains(item.SourceId)) errors.Add("Invalid dependency sourceId.");
            if (string.IsNullOrWhiteSpace(item.TargetId) == (item.UnresolvedTarget is null))
                errors.Add("A dependency needs exactly one targetId or unresolvedTarget.");
            if (!string.IsNullOrWhiteSpace(item.TargetId) && !entityIds.Contains(item.TargetId))
                errors.Add("Invalid dependency targetId.");
            if (item.UnresolvedTarget is { } unresolved &&
                (string.IsNullOrWhiteSpace(unresolved.Description) || string.IsNullOrWhiteSpace(unresolved.Diagnostic)))
                errors.Add("An unresolved target needs a description and diagnostic.");
            if (item.Completeness is not ("complete" or "partial"))
                errors.Add("Invalid dependency completeness.");
            if (item.UnresolvedTarget is not null && item.Completeness == "complete")
                errors.Add("An unresolved dependency cannot be complete.");
            if (bundle.Completeness == "complete" &&
                (item.UnresolvedTarget is not null || item.Completeness != "complete"))
                errors.Add("Complete evidence cannot contain unresolved or partial dependencies.");
        }
        foreach (var omission in bundle.Omissions)
            if (!IsRelativePath(omission.Scope, allowRoot: true) || string.IsNullOrWhiteSpace(omission.Reason))
                errors.Add("Invalid omission.");
        return errors;
    }

    public static bool IsRelativePath(string? path, bool allowRoot = false)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        path = path.Replace('\\', '/');
        if (allowRoot && path == ".") return true;
        if (path.StartsWith('/') || path.Contains(':')) return false;
        return path.Split('/').All(IsSafeSegment);
    }

    private static bool IsSafeSegment(string segment)
    {
        if (segment.Length == 0 || segment is "." or ".." || segment.Any(char.IsControl))
            return false;
        if (!OperatingSystem.IsWindows()) return true;
        if (segment.EndsWith(' ') || segment.EndsWith('.') || segment.IndexOfAny(['<', '>', '"', '|', '?', '*']) >= 0)
            return false;
        var name = segment.Split('.')[0].TrimEnd(' ');
        if (name.Equals("CON", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("PRN", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("AUX", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("NUL", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("CONIN$", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("CONOUT$", StringComparison.OrdinalIgnoreCase))
            return false;
        return name.Length != 4 ||
            !(name.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ||
              name.StartsWith("LPT", StringComparison.OrdinalIgnoreCase)) ||
            name[3] is not (>= '1' and <= '9' or '\u00b9' or '\u00b2' or '\u00b3');
    }

    private static void ThrowIfInvalid(EvidenceBundle bundle)
    {
        var errors = Validate(bundle);
        if (errors.Count != 0) throw new InvalidDataException(string.Join(" ", errors));
    }
}
