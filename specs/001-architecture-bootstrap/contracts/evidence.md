# Language-Neutral Evidence Contract

## Version 1 Boundary

The adapter exports one machine-readable bundle under the confirmed workspace's
`architecture/generated/evidence/`, plus a digest manifest. The common consumer contract
uses the entities and fields defined in [data-model.md](../data-model.md); it does not
expose a Roslyn syntax tree or other analyzer-specific responses. These JSON files are
documentation-supporting generated artifacts, not application code.

Minimum neutral collections are `buildUnits`, `artifacts`, `modules`, `symbols`, and
`dependencies`. All entities have unique deterministic IDs within a bundle. Each
dependency has a source ID, a target ID or an explicitly unresolved target, and a source
citation. Paths in citations and inputs are workspace-relative. Model consumers may not
invent missing links or interpret neutral kinds as an accepted architecture style.

The envelope includes `schemaVersion`, `scope`, `producer`, `inputs`, `generatedAt`,
`omissions`, and `completeness`. The scope lists analyzed and excluded roots and build units;
omissions record unresolved or failed work. An analyzer failure cannot produce a
success-shaped empty bundle. A partial bundle remains partial even if its JSON is valid.

## Version 1 Record Shape

The bundle is a UTF-8 JSON object; the collections are arrays, including when empty.
Identifiers are opaque strings and must be deterministic for an unchanged logical input;
references use those identifiers, not display-name matching. All citations contain a
workspace-relative `path` and a location or key where available.
Every citation must refer to an input captured within the included, non-excluded scope.

| Collection | Required fields per record |
|---|---|
| `buildUnits` | `id`, `name`, `citations` |
| `artifacts` | `id`, `name`, `buildUnitId`, `citations` |
| `modules` | `id`, `name`, `ownerId`, `citations` |
| `symbols` | `id`, `name`, `kind`, `ownerId`, `citations` |
| `dependencies` | `id`, `sourceId`, `targetId` or `unresolvedTarget`, `kind`, `citations`, `completeness` |

`ownerId`, `sourceId`, and resolved `targetId` reference records in the bundle; unresolved
targets carry a description and diagnostic rather than a fabricated ID. Kinds use a
documented neutral vocabulary; unsupported concepts use `other`, not new language-specific
orchestration. An unresolved dependency has `partial` completeness. Each scope records
included and excluded roots and build unit IDs. Producer identifies adapter and analyzer
versions; inputs include content digests, scope membership, build configuration, and
dependency state when verifiable. Each omission
identifies the affected scope and reason. `completeness` is `complete`, `partial`, or
`failed`; `complete` requires full confirmed in-scope analysis, while `failed` is a
failure result rather than an apparently successful empty graph.

### Neutral kind vocabulary, version 1

Symbols use `container`, `type`, `callable`, `data`, `event`, or `other`. Dependencies
use `reference`, `call`, `inheritance`, `implementation`, `containment`, or `other`.
These describe observed code facts, not an adopted architecture style. Adapters must not
silently promote unsupported or unresolved facts into resolved relationships.

## Validation and Lifecycle

1. Check supported schema major version, required fields, unique IDs, references, and
   relative paths. Reject malformed or escaping paths, control characters, Windows-reserved
   path segments on Windows, and unsupported major versions.
2. Check bundle bytes against the recorded manifest; a missing or mismatched digest makes
   the bundle invalid. Digests do not provide tamper-proof provenance if both files can
   be edited.
3. Compare recorded inputs, relevant configuration, and scope membership with the current
   workspace snapshot. Added, changed, missing, or unreadable in-scope inputs make the
   evidence stale or unverifiable. If dependency state or scope cannot be enumerated or
   rechecked, freshness is unverifiable, not presumed.
4. Examine completeness and omissions before making a claim; missing coverage must be
   surfaced. No partial or stale bundle may be represented as complete and current.
5. Regenerate through the adapter rather than hand-editing evidence. Only replace recognized,
   unchanged package-generated files, using an interruption-safe publication strategy.
   Otherwise report a conflict and ask the user; a failed regeneration must preserve the
   prior bundle rather than publish an apparently valid empty result.

The publisher stages a uniquely named immutable generation containing `bundle.json` and
`manifest.json`, then switches `current.json` to the new manifest with a same-directory
rename. Interrupted generations may remain unreferenced. Existing pointers and generated
files are checked before replacement; unexpected or edited content is a conflict. The
publisher lock coordinates cooperating writers, not hostile concurrent filesystem changes.

## Conformance Fixtures

Each adapter must pass shared fixtures covering: a minimal complete project with a
cross-module dependency; a multi-build-unit project; an unresolved reference; a partially
unreadable scope; identical input determinism; a modified evidence file; changed and newly
added source inputs; unknown schema version; duplicate IDs; and a path escaping the workspace. Fixtures
assert equivalent neutral semantics, explicit omissions, and fail-closed validation rather
than language-specific output shapes. Compare stable graph content independently of
generation timestamps. Tests use synthetic data, not consumers' code.
