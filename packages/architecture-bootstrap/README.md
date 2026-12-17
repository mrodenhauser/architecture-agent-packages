# Architecture Bootstrap

This package is under development. It contains an architecture bootstrap agent, scaffold
and tool-readiness skills, a .NET adapter, and shared instructions. The .NET MCP can
evaluate a single C# project in a restricted local Docker container and produce partial
neutral evidence. It does not resolve external dependencies or verify actual build
bindings. Local synthetic Docker and stdio tests passed; installed-host integration and
the complete workflow remain unverified.

The agent presents its intended actions and asks for the relevant decisions before making
changes. If a skill or capability is unavailable, it reports the affected work as pending
instead of assuming a result. MCP connectivity does not establish project-aware extraction
readiness.

The adapter accepts at most 100 selected C# files totaling 10 MiB, with up to 25 files
per page. Scope snapshots stop at 100,000 files, 100,000 directories, or 512 MiB. A limit, parse error,
unresolved import, unavailable dependency state, or incomplete analysis must be reported;
none establishes complete and current evidence.

APM package installation and agent execution are separate actions. Installation can
modify the consumer's agent configuration; preview and approve those effects. At runtime,
the agent must respect the consumer's principles and restrict ordinary repository writes
to documentation under the confirmed workspace's `architecture/` folder.

For each missing tool, the agent asks for an installation scope. Declining or denying an
action leaves that capability pending; the agent continues independent work. If the host
requires configuration outside the documentation boundary, the agent gives manual
instructions rather than writing it. Start or restart MCP servers and install IDE
extensions yourself when prompted. Installed and connected are reported separately.
Review out-of-boundary changes and perform them yourself only if your governance permits
them. If a host denies an action, leave it pending; do not retry it through another tool,
command, or location. Continue only independent authorized actions.

For VS Code, consult its guides for [MCP servers](https://code.visualstudio.com/docs/agent-customization/mcp-servers)
and [extensions](https://code.visualstudio.com/docs/configure/extensions/extension-marketplace).
The [LikeC4 extension](https://marketplace.visualstudio.com/items?itemName=likec4.likec4-vscode)
is optional and does not establish MCP connectivity. For another IDE, use its own server
and extension documentation. Review extension licenses and privacy before installation:
some diagram previews send diagram content to a remote rendering service.

## Package assets

- [Manifest](apm.yml): package metadata and LikeC4, PlantUML, and .NET MCP registrations.
  Their deployment was checked. A manually configured PlantUML server connected in a
  disposable Copilot CLI host; the original APM registrations were not verified live.
- [Bootstrap agent](.apm/agents/architecture-bootstrap.agent.md): root selection,
  workflow routing, permissions, and per-item reporting.
- [Instructions](.apm/instructions/architecture-bootstrap.instructions.md): consumer
  authority, evidence, and documentation boundaries.
- [Scaffold skill](.apm/skills/architecture-scaffold/SKILL.md) and its
  [candidate assets](.apm/skills/architecture-scaffold/assets/architecture/): directory
  layout and conditional adoption.
- [Tooling skill](.apm/skills/architecture-tooling/SKILL.md): stack detection, tool
  decisions, readiness, separate npm dependency locks for the modeling tools, and
  [report format](.apm/skills/architecture-tooling/references/bootstrap-report.md).
- [.NET adapter skill](.apm/skills/dotnet-architecture-evidence/SKILL.md): preliminary
  preparation guidance, isolation requirements, and a local evidence server.

## Principles and known divergences

The package guidance is intended to implement the repository constitution:

| Principle | Package approach |
|---|---|
| I: Language-agnostic guidance | Route language-specific work through adapters and expose versioned neutral evidence; the .NET adapter is not yet operational end to end. |
| II: Evidence over inference | Cite sources, check tools, and flag missing, stale, invalid, or incomplete evidence. |
| III and VII: Consumer authority and bounded writes | Follow accepted repository decisions, ask about conflicts, and limit ordinary writes to `architecture/`. |
| IV: Opt-in traceability | Do not invent gates or adopt registries without authorization. |
| V: User-controlled ADRs | Report divergence and recommend, but do not impose, an ADR process. |
| VI: Opt-in feedback | Do not create fitness functions or functional tests without authorization. |

These are implemented instructions with partial synthetic agent checks, not a fully
verified end-to-end workflow. No modeling vocabulary or governance is adopted merely
by installing this package.

## Runtime and evidence limits

| Environment | Current verification |
|---|---|
| Windows with .NET 10 and local Docker Desktop | Synthetic project evaluation, partial publication, safety checks, and a local MCP call passed. Installed-host integration remains unverified. A prior link-safety scenario could not complete because of host approval. |
| Linux and macOS | Agent and package behavior not tested; project evaluation is currently unavailable. |
| APM 0.40.2 on Windows | A clean source-only bundle and a local source directory deployed agent, instruction, skill, scaffold, and server source files and registered all three MCPs in disposable Copilot workspaces. A longer workspace path failed with `WinError 3`; a shorter path succeeded. A manually configured PlantUML MCP was called from Copilot CLI; the unchanged APM registrations and interactive behavior remain unverified. |

The adapter records input and bundle digests and can detect ordinary edits or stale
inputs. These are not tamper-proof if both evidence and manifest are editable. A missing
or unverifiable dependency snapshot is not fresh evidence, and partial results must never
be represented as complete. The adapter publishes partial evidence only with separate
authorization; dependency freshness is unverifiable without a dependency snapshot.

Project evaluation requires explicit extraction and evaluation approvals, confirmation
of a trusted local Docker Desktop Linux daemon, and the pre-existing Linux amd64 SDK image
with local image ID `sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71`.
The server does not install Docker or pull images. The ID pins the image but does not
establish its provenance or licensing; review and obtain it through an approved process.
The container has no network, a recursively read-only workspace mount, a read-only root,
an unprivileged user, resource limits, and bounded time and output. **The entire workspace
is readable inside it**, including paths excluded from evidence. Docker and the host must
be trusted; container isolation is not a guarantee against malicious code. Unsupported
platforms and configurations fail closed. Evaluation uses the pinned .NET 10 SDK and
default configuration only; generated sources, other configurations, target frameworks,
external dependencies, and actual build bindings are not fully analyzed.

## Licensing and dependency selection

Prefer open-source MIT and Apache-2.0 components, and review the exact version and its
transitive licenses before installing or redistributing it. Candidate upstream licenses:

| Component | Upstream license | Status |
|---|---|---|
| [APM](https://github.com/microsoft/apm/blob/main/LICENSE) | Apache-2.0 | Version 0.40.2 deployed clean source and bundle fixtures; a longer installation path failed on Windows. |
| [LikeC4](https://github.com/likec4/likec4/blob/main/LICENSE) | MIT | Candidate includes a Graphviz WASM dependency; bundled licensing and integration are not verified. |
| [Node.js](https://github.com/nodejs/node/blob/main/LICENSE) | MIT, with third-party notices | Versions 22.23.3 and 26.15.0 ran both locked MCPs in a disposable Windows fixture. |
| [.NET](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) and [Roslyn](https://github.com/dotnet/roslyn/blob/main/License.txt) | MIT | Project evaluation and Roslyn facts are explicitly partial. Review the SDK container image and bundled components separately. |
| [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/LICENSE) | Apache-2.0 for the restored `2.4.1` package | The MCP project builds and responds over local stdio; installed-host connectivity remains unverified. |
| [PlantUML](https://github.com/plantuml/plantuml/blob/master/LICENSES.md) | Separate MIT and Apache-2.0 distributions available | The Node MCP may include Graphviz under EPL-2.0; the default Java distribution is GPL. |
| [OpenJDK](https://openjdk.org/legal/gplv2+ce.html) | GPLv2 with Classpath Exception | A Java runtime is separate from the MIT CLI JAR; no permissively licensed runtime has been verified. |

PlantUML's MIT/Apache variants lack certain features of its GPL distribution. The
official Node MCP documents SVG rendering and syntax checking, but those features have
not been verified here. Its `@viz-js/viz` dependency can bundle Graphviz, whose current
license is [EPL-2.0](https://graphviz.org/license/). LikeC4's candidate similarly
declares a Graphviz WASM dependency, whose exact bundled license remains unverified.
The project owner has accepted proceeding with these core tools where licensing is not
highly restrictive; EPL-2.0 alone is not treated as a blocker. Review exact distributions,
notice and source-availability obligations, and the consuming repository's policies.
**Risk:** noncommercial use does not itself remove license obligations when covered
components are distributed. Review them again before redistributing or modifying Graphviz.
The LikeC4 npm lock also records `lightningcss` and its platform packages as MPL-2.0,
another weak-copyleft license; review its file-level obligations and bundled notices before
redistribution or modification. npm metadata does not establish every bundled license.
The manifest declares MCPs using existing executables; it does not install or pin
those executables. The .NET entry requires a separately built `ArchitectureEvidenceMcp`
and an absolute `ARCHITECTURE_EVIDENCE_WORKSPACE` environment value; verify the selected
binary and reported workspace before extraction. The tooling skill includes separate npm lockfiles for approved
installations; configure each selected executable and verify its version before use.
APM may hold back self-defined servers from dependencies pending consumer approval; do
not bypass that decision. In our APM 0.40.2 local-package tests, all three registrations
were written without an APM approval prompt. Host trust and start decisions remain separate.
Both locked MCPs initialized through a local test client on Windows with session-local
Node.js 22.23.3 and 26.15.0. A separate disposable Copilot CLI test called the PlantUML
version tool after manually configuring its executable; this does not verify the original
APM registration or rendering.
Bootstrap only requires a presence and live-connection check. The CLI's Java prerequisite remains pending
unless its runtime meets those requirements or the user authorizes an exception. The MIT
PlantUML `1.2026.10` JAR ran successfully with session-local Eclipse Temurin
`21.0.13.1+2` on Windows; that Java runtime is GPLv2 with the Classpath Exception.

A [community alternative](https://registry.npmjs.org/diagrams-mcp-server/0.11.0)
declares MIT and advertises PlantUML support, but also exposes diagram deletion and
codebase inspection. Its distribution, transitive licenses, and trust boundaries remain
unverified; it is not selected or registered.

The .NET server project pins Roslyn `5.12.0`, .NET hosting `10.0.14`, and
MCP C# SDK `2.4.1`; the MCP built and completed a local stdio smoke check.
The tested .NET SDK was `10.0.400`; the manifest's `x-tested-toolchain` records
tested versions as metadata, not automatic installation or enforcement.
The modeling tools' [LikeC4 lock](.apm/skills/architecture-tooling/references/likec4-runtime/package-lock.json)
and [PlantUML MCP lock](.apm/skills/architecture-tooling/references/plantuml-mcp-runtime/package-lock.json)
pin npm dependencies and registry integrity values for separately approved installations.
LikeC4 `1.61.1` and `@plantuml/mcp-js` `0.2.4` were installed and connected in a
disposable Windows test environment, not system-wide. Review their full transitive
dependency licenses and integrity before distribution.
The locally restored .NET server lock contains 35 packages whose NuGet metadata declares
MIT (33) or Apache-2.0 (2); this metadata review is not an executable compatibility test.

APM 0.40.2's `pack --dry-run` included generated .NET `bin` and `obj` files in this
development checkout. Do not publish a bundle made from a built checkout without first
ensuring build outputs and machine-specific intermediate files are excluded.

The scaffold candidates were supplied by the user from a local reference tree without a
separate license file. Confirm redistribution rights before publishing those assets.
