# Data Model: Architecture Workspace Bootstrap

## Workspace and Authorization

**WorkspaceSelection** identifies one confirmed workspace root and the evidence used to
select it. A root may be nested inside a repository; it is not inferred from the nearest
Git root. Multiple plausible roots require an explicit choice.

**AdoptionDecision** records the source and scope of accepted architecture conventions or
an explicit user decision. States are `adopted`, `declined`, and `undecided`. A directory's
existence alone does not establish adoption. An undecided or conflicting convention blocks
only the dependent asset; it does not authorize replacing existing content.

**InstallDecision** records a tool, proposed source and version, chosen scope and location,
and any required permissions. Before installing each missing tool, the user chooses the
scope. Absence of a choice, denial, or an incompatible repository policy leaves that step
pending or blocked; it is not a successful installation.

## Scaffold and Readiness

**ScaffoldEntry** contains a path relative to `architecture/`, an entry kind (directory,
documentation, configuration, or generated-evidence location), the relevant adoption
decision, and an outcome: `created`, `reused`, `pending`, `conflict`, or `failed`.
Existing content is never overwritten by a rerun. Physical paths and symbolic links must
be resolved and checked before any write.

**ToolReadiness** identifies the capability, selected tool and version when known,
installation scope and location, and independent installation, configuration, and live
connectivity checks. Overall outcomes distinguish `ready`, `pending_user_action`,
`unsupported`, and `failed`; installed is not synonymous with reachable. Diagnostics
include a reason and actionable next step for every non-ready outcome.

**DetectionResult** names each detected stack, the workspace-relative evidence paths that
support it, its confidence (`confirmed`, `ambiguous`, or `unsupported`), and the relevant
adapter if available. Detection must also distinguish no code from code whose stack is
unknown. Mixed workspaces may contain more than one result.

## Shared Evidence Bundle

The adapter produces a versioned **EvidenceBundle** for a confirmed workspace and analysis
scope. Only the adapter may interpret its language-specific tool responses; other package
assets consume the language-neutral bundle.

| Field | Meaning and validation |
|---|---|
| `schemaVersion` | Explicit contract version; consumers reject unsupported major versions. |
| `scope` | Confirmed workspace-relative included roots, exclusions, and build units. Paths must not escape the confirmed root. |
| `producer` | Adapter identity/version and actual analyzer identity/version, with verification status. |
| `inputs` | Enumerated scope membership, paths and content digests for analyzed inputs, plus relevant build configuration and dependency-resolution state. |
| `generatedAt` | UTC generation timestamp; it is provenance, not proof of freshness. |
| `buildUnits` | Buildable or analyzable groupings, with stable IDs and source citations. |
| `artifacts` | Produced or declared artifacts, linked to their build units. |
| `modules` | Language-neutral named groupings linked to their parent build unit or artifact. |
| `symbols` | Identified symbols with stable IDs, neutral kind, owner, and source location where available. |
| `dependencies` | Directed relationships between known entities or explicitly unresolved targets, with source citations and completeness status. |
| `omissions` | Excluded or failed inputs, unresolved references, diagnostics, and reasons. |
| `completeness` | `complete` only when all confirmed in-scope inputs and dependencies were analyzed; otherwise `partial` or `failed`. |

IDs must be deterministic for the same logical entity within the same scope and must not
rely on display names alone. Each reported relationship must identify its source evidence.
Consumers must not infer missing links or transform partial results into complete claims.
The minimum neutral record shape and serialization are specified in
[contracts/evidence.md](contracts/evidence.md); implementation must document and version
the neutral kind vocabulary.

**EvidenceManifest** records the bundle paths and their content digests, including the
input snapshot and schema version. Regeneration computes a new manifest; consumers compare
file digests, scope membership, and current input snapshot before treating evidence as valid
and fresh. If scope or dependency state cannot be rechecked, freshness is unverifiable. A
missing manifest, digest mismatch, unreadable input, or stale snapshot is an explicit
non-ready result. A local digest detects ordinary edits but is not proof against an actor
who can modify both the evidence and its manifest.

## Transitions and Invariants

1. Select workspace and inspect existing content; ask for ambiguous root or adoption.
2. Plan non-destructive scaffold actions and separate tool installations by scope.
3. Execute only approved, policy-compliant actions. A blocked tool stops dependent actions,
   while unrelated setup continues.
4. Report each scaffold and tool outcome; request MCP start and IDE extension actions.
5. On explicit extraction, the adapter checks MCP reachability, collects deterministic
   facts, emits normalized evidence and omissions, and writes the manifest.
6. On consumption, validate schema, integrity, freshness, and completeness. Never treat
   missing, edited, stale, invalid, or partial evidence as reliable and complete.

Setup does not generate application source or fitness tests. It does not silently adopt
architecture styles, vocabulary, registries, or governance.
