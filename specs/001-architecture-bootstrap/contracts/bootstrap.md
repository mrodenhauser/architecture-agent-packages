# Bootstrap and Adapter Contracts

## Invocation

The package exposes a bootstrap agent, documentation-scaffold skill, tool-readiness skill,
and .NET adapter skill, with package instructions routing to them. Agent-facing inputs are:

- Confirmed workspace root or enough workspace context to propose one.
- Accepted principles and known architecture artifacts, or explicit identification of gaps.
- Optional user-selected scope for each missing tool, given only after its effects are shown.

When root selection is ambiguous, ask before writing. Scan only within the selected scope;
do not infer the architecture from directory names. Preserve existing files, existing
vocabularies, and the consuming repository's accepted decisions.

## Bootstrap Results

Return a human-readable report with a separate entry for each scaffold asset, detected
stack, required tool, and MCP. Each entry states its identity, action, result, evidence or
diagnostic, and next action when not ready. Installed, configured, and connected are
separate observations.

Prepare tools only after a per-tool scope decision and necessary permissions. Do not execute
a denied action or silently try another route to achieve it. If an MCP needs a restart,
report `pending_user_action`, prompt the user to start it, and verify connectivity on a
subsequent check; do not claim readiness beforehand. Give IDE-specific extension guidance
only when the IDE is known; otherwise provide general guidance. Do not install IDE
extensions.

An unavailable tool stops dependent operations, but does not stop independent scaffold
and tool preparation. Never hide failed setup behind an empty graph or fabricated facts.
Stack-specific logic is delegated to an adapter; unsupported or uncertain stacks are
reported separately. Actual code extraction is a separate, explicit request.

## Filesystem Boundary

Ordinary package writes in a consuming repository are confined to architecture
documentation beneath the confirmed root's `architecture/`. Existing repository principles
remain authoritative: a user scope selection is not permission to override them.
Proposals that require repository changes outside that boundary, including editor or MCP
configuration, are reported with explicit manual steps or deferred until the repository's
governance permits them. Do not modify application source code. External installation or
other machine-level effects require their own explicit scope choice and runtime permissions.

An existing file is reused only after compatibility is established; any different content,
symlink escape, inaccessible destination, conflicting vocabulary, or ambiguous ownership is
reported without overwrite. Adopt opinionated template content only when the user explicitly
authorizes it or accepted repository sources already do so. Gate IDs and enforcement claims
must not be invented.

## Adapter Boundary

The .NET adapter receives a confirmed scope and returns either a validated
[EvidenceBundle](evidence.md) with explicit completeness and omissions or a structured
failure with remediation. It verifies the Roslyn MCP is live before invoking it. Project
loading may execute workspace-defined build logic; require workspace trust and explicit
approval and stop if a compliant evaluation cannot be performed. Redirect tool-generated
logs and temporary output outside the consumer repository or to an approved location.
Raw language-specific MCP responses are adapter-internal and are not passed to
language-neutral orchestration. Adapters for additional languages must pass the same
contract fixtures without changing the bootstrap orchestration.
