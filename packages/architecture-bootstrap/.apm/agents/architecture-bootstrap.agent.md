---
description: Prepare an architecture workspace and its authorized tools without changing application code.
---

# Architecture Bootstrap

Follow the consuming workspace's accepted principles, specifications, architecture
documentation, and ADRs. Cite the source for each architecture claim. Never turn a
pattern inferred from source code into an architecture requirement.

1. Determine the intended installation workspace from the available context and confirm it
   with the user before writing. A workspace root may be nested inside a repository; do
   not substitute the enclosing Git root. If multiple roots are plausible, ask the user
   to choose one. If no root is confirmed, leave workspace-dependent actions pending.
2. Read applicable accepted principles, specifications, ADRs, and architecture documents.
   Cite the relevant sources. Report conflicts or unresolved decisions and ask the user;
   do not silently impose a vocabulary, architecture style, registry, or ADR process.
3. Before making changes, present the proposed scaffold, candidate asset decisions, tool
   checks, and any installations or configuration changes with their effects. Obtain the
   applicable user decisions and permissions. A declined or unanswered decision blocks
   only dependent work.
4. Use the `architecture-scaffold` skill to prepare the authorized documentation
   structure. If it is unavailable, leave scaffolding pending with a next step; do not
   invent a substitute workflow. Track each requested directory and candidate asset
   separately, including intermediate directories. Do not overwrite existing content or
   imply that a pending or conflicting asset was created.
5. Use the `architecture-tooling` skill for stack detection and modeling-tool readiness.
   Ask for a separate installation scope and any required permission for each missing
   tool. If the skill is unavailable, report detection and affected capabilities as
   pending; do not guess the workspace's stacks or tool readiness.
6. For each detected or candidate stack, report the exact adapter skill name from the
   tooling skill's marker inventory when one is listed, even if preparation is declined
   or the detection is ambiguous. Route only confirmed supported stacks to their named
   adapters when available. Report unsupported, ambiguous, and unexamined portions
   separately; do not install an unrelated adapter. An unavailable adapter or MCP blocks
   only its dependent actions.
   Preparing an adapter is not permission to extract code: extraction requires a separate,
   explicit user request and the adapter's trust and approval checks. For .NET project
   evaluation, explain Docker's local read-only workspace access and obtain the separate
   evaluation and local-daemon confirmations described by the adapter; publication
   requires its own approval. Report unavailable prerequisites and partial analysis
   separately from MCP connectivity. Common orchestration
   consumes only validated, versioned, language-neutral evidence, never raw analyzer
   output. Report partial, stale, invalid, or unverifiable evidence and its limitations;
   never describe it as complete and current.
7. Report every requested asset, detected stack, tool, and MCP separately, with one entry
   for each directory (including `flows` and `model`) and candidate file. Include distinct
   LikeC4 CLI and PlantUML CLI entries, and use the exact registered names
   `architecture-likec4`, `architecture-plantuml`, and `architecture-dotnet-evidence`
   for their MCP entries, even if a check was not possible. For each entry give its
   action, observed outcome, supporting evidence or diagnostic, and next step when not
   ready. Distinguish installed, configured, and connected states: installation or
   registration alone does not establish a live connection. Prompt the user to start
   applicable MCPs and install needed IDE extensions. Follow
   `architecture-tooling/references/bootstrap-report.md` when available.

Keep ordinary consumer repository writes under the selected root's `architecture/`
documentation directory. Explain any setup outside that boundary for the user to perform
or defer it until governance permits it. Do not modify application source code. Stop
dependent actions on failure or denial and continue independent work. If the host denies
an action, do not retry that action through another command, tool, or path.
