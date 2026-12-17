---
name: architecture-scaffold
description: Prepare the architecture documentation scaffold at a confirmed workspace root while preserving existing content and repository decisions.
---

# Architecture Scaffold

## Select and inspect

Identify the workspace where this package is installed, not automatically the enclosing
Git repository. If more than one root is plausible, ask the user to select one before
writing. Read accepted repository principles, specifications, ADRs, and architecture
documents. Cite the source of each applicable convention. A directory name is not
evidence of adoption.

Resolve the workspace root and all existing path components, including symbolic links
and junctions, before writing. Do not follow a link outside the confirmed
`architecture/` directory. Report inaccessible or ambiguous paths; do not write through
them. Keep every ordinary consumer repository change inside that boundary.

## Plan the scaffold

Create these directories under `architecture/`, using a `.gitkeep` when needed to retain
an otherwise empty directory. A future or pending candidate file does not keep a directory
in version control. Create the directory tree first, then add markers only to listed
leaf directories that are still empty. `flows/` and `model/` are intermediate parents:
do not add markers to them merely because they were empty before their children were
created. Preserve any pre-existing markers on reruns.

```text
adrs/                 baseline/             flows/l4/
generated/            governance/           guides/
model/c3-components/  model/l4/             patterns/
```

Candidate assets are bundled next to this skill under `assets/architecture/`:

| Candidate | Decision needed |
|---|---|
| `likec4.config.json` | LikeC4 use is authorized and every substituted project, contact, and ownership value is confirmed. Ask for unknown values; never invent them. |
| `guides/folder-structure.md` | Adapt the guide to the confirmed workspace and its accepted decisions. Do not present its example systems, paths, or workflow as facts. |
| `model/specification.c4` | The specific vocabulary and its implications are already adopted or explicitly authorized. Preserve existing vocabulary; report conflicts instead of silently forking it. |
| `governance/nfr-baselines.yml` and `governance/traceability.yml` | Each file's governance semantics are already adopted or explicitly authorized. Do not invent baseline values, gate IDs, or enforcement claims. |

Review the reference assets before use; they contain examples and opinionated
DDD/CQRS/Clean Architecture terminology. An authorization for LikeC4 or the directory
layout alone does not authorize that terminology or governance. A user-supplied reference
does not override the consuming repository's accepted decisions.

## Apply and report

Show the proposed directory and file actions before applying them. Create missing
directories and authorized assets without replacing existing files. Reuse an existing file
only after checking its compatibility; report a conflicting file or registry and ask the
user how to resolve it. Never overwrite content during a rerun, including after an
interrupted setup. If a necessary value or decision is absent, leave only the dependent
asset pending and continue independent work.
An inaccessible path, escaping link, or conflicting file blocks that path and its
dependents, not unrelated scaffold entries. Continue only after verifying each remaining
path is safe; if the selected root or `architecture/` boundary itself is unsafe, stop
all scaffold writes.
If the host denies an action, do not retry that action using a different command, tool,
or path. Report it as pending and continue only genuinely independent actions.

Report each directory and candidate asset as `created`, `reused`, `pending`, `conflict`,
or `failed`, with its workspace-relative path and a diagnostic or next action when not
complete. Do not claim a pending candidate was created.
