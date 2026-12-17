# Research: Architecture Workspace Bootstrap

Research date: 2026-12-13. Public documentation was reviewed; no consumer source code was
sent to the researched services. Subsequent local installation and runtime checks are
recorded in [quickstart.md](quickstart.md).

## APM Package Delivery

**Decision**: Ship a single versioned APM package with `.apm/` agents, skills, and
instructions, declare external APM/MCP dependencies in `apm.yml`, and test that the
installed skill includes its companion templates and server resources. Pin tested versions
and honor APM's executable approvals and consumer policies.

**Rationale**: APM hoists `.apm/` primitives into target-specific runtime directories;
its manifest declares APM and MCP dependencies. Self-defined transitive MCPs may be held
back pending user approval. Agent execution must not silently bypass that approval or
assume source-tree-relative resources survive installation.

**Alternatives considered**: Unpackaged prompts and implicit globally installed servers
were rejected because they bypass package versioning and declared dependencies.

**Sources**: [APM package types](https://microsoft.github.io/apm/reference/package-types/),
[manifest schema](https://microsoft.github.io/apm/reference/manifest-schema/) (working
draft), and [MCP dependency guidance](https://microsoft.github.io/apm/consumer/install-mcp-servers/).

## Modeling Tools

**Decision**: Keep LikeC4 and PlantUML as separate capabilities and proceed with the
official MCP candidates subject to dependency review and consumer policy. The user
specifically authorized proceeding unless licensing is highly restrictive; EPL-2.0 alone
is not treated as disqualifying. Consider the official `plantuml-mit` CLI
separately, with its Java runtime reviewed independently. Bootstrap checks installation
and live connection; do not claim untested MCP features work.

**Rationale**: LikeC4 documents both the CLI's `mcp` command and a standalone MCP package.
The originally researched Java MCP documents only `plantuml_version` and its build
references the default PlantUML engine. The official Node MCP declares MIT and documents
syntax and SVG rendering, but its dependency range can resolve to a Viz.js distribution
whose recorded source revision builds Graphviz 16.1.3. Current Graphviz is EPL-2.0.
LikeC4's candidate also depends on a Graphviz WASM package; its exact bundled Graphviz
version and license remain unverified. Neither candidate is approved as permissive-only
on the basis of its npm license field alone. Per-tool scope and approval remain mandatory.

**Risk — Graphviz licensing and redistribution**: The project owner expects noncommercial
use and does not anticipate modifying Graphviz, and has chosen to proceed with these
core tools rather than block on weak copyleft alone. EPL-2.0 can impose obligations when
covered components are distributed, including source availability and notices; those
obligations can apply to noncommercial distribution too. Confirm the exact components,
their licenses and notices, and any obligations before redistribution or modification.
This risk does not grant an exception to a consuming repository's license policy.
The LikeC4 npm lock also records `lightningcss` 1.33.0 and its platform packages as
MPL-2.0. Review their file-level obligations and notices before redistribution or
modification; npm metadata alone does not establish bundled licensing.

**Alternatives considered**: Assuming an IDE extension provides all tools was rejected
because IDE extension installation is a separate user action. The community
[`diagrams-mcp-server` 0.11.0](https://registry.npmjs.org/diagrams-mcp-server/0.11.0)
declares MIT, Node.js >=18, and dependencies on the MCP SDK and Zod. Its
[project documentation](https://github.com/mohammad-emad-dev/diagrams-mcp-server)
describes diagram deletion and codebase inspection as well as optional external rendering.
It is a technical preview and is not selected: its distributed artifact, transitive
licenses, trust boundaries, and compatibility remain unverified. Requests to inspect its
upstream package and server definitions were denied; do not retry without authorization.

**Sources**: [LikeC4 CLI](https://likec4.dev/tooling/cli/),
[LikeC4 MCP](https://likec4.dev/tooling/ai-tools/),
[PlantUML CLI](https://plantuml.com/command-line),
[PlantUML licensing](https://github.com/plantuml/plantuml/blob/master/LICENSES.md), and
[official Node MCP](https://github.com/plantuml/plantuml/blob/master/plantuml-mcp-js/README-NPM.md).
The [`@viz-js/viz` 3.32.0 build recipe](https://raw.githubusercontent.com/mdaines/viz-js/44397a8d60f027e6b1a2f59406424c6371f4bda9/packages/viz/backend/Dockerfile)
builds Graphviz 16.1.3; see [Graphviz's license](https://graphviz.org/license/).
The package tarballs and the LikeC4 renderer's bundled license have not been independently
audited. Metadata is not a substitute for reviewing the distributed artifacts.
The older [Java MCP](https://github.com/plantuml/plantuml-mcp) source is MIT, but its
[build](https://github.com/plantuml/plantuml-mcp/blob/80e3322fdc734ac7a75a0249fa2a264cb518c286/build.gradle.kts)
references the default engine, whose default distribution is GPL. Review the licenses
and integrity of all selected transitive dependencies before use or redistribution.

## Roslyn Extraction

**Decision**: Implement and ship a small package-owned, local stdio Roslyn MCP and a .NET
adapter. Use the supported .NET 10 LTS runtime and SDK; acquire build inputs using the
analyzed project's own SDK configuration. The MCP returns structured, bounded, paginated
facts and load diagnostics; the adapter emits the neutral contract and records omissions.
Choose exact dependency versions at implementation and lock them for reproducible builds.
Loading .NET projects can execute project-defined build logic or trigger writes; require
workspace trust and explicit informed approval, use a safe evaluation strategy and
controlled output locations, and report when the boundary cannot be guaranteed rather
than treating project evaluation as harmless.

**Rationale**: A public [community Roslyn MCP candidate](https://github.com/carquiza/RoslynMCP)
documents search, references, and project dependency analysis, but the inspected
[command implementation at commit `4691f95`](https://github.com/carquiza/RoslynMCP/blob/4691f95d52b6c7b29f120659aa564e8abef48e46/RoslynMcpServer/Tools/CodeNavigationTools.cs)
limits search results per group and formats dependency summaries rather than exposing a
complete structured graph. It cannot be assumed to satisfy the evidence contract. The
package-owned server permits explicit completeness, pagination, diagnostics, and stable
neutral conversion instead of inference.

**Alternatives considered**: Using the community server as-is was rejected for complete
evidence; parsing its truncated prose or asking an agent to infer missing edges is not
acceptable. A direct compiler helper alone does not satisfy the requested MCP integration.
No claim is made that the package-owned server is already implemented or verified.

**Sources**: [MCP C# server quickstart](https://learn.microsoft.com/en-us/dotnet/ai/quickstarts/build-mcp-server),
[.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).
.NET 10 is LTS; .NET 8 and 9 are out of support as of the research date.

## Evidence and Governance

**Decision**: Convert raw analyzer responses within the adapter to the common versioned
contract, record complete scope and omissions, and verify both output digests and current
input state, including scope membership. Expose claims only to the extent covered by
valid, fresh evidence.

**Rationale**: This supports language-independent consumers and makes partial analysis and
ordinary hand edits visible. A writable digest manifest cannot prove authenticity against an
actor who can edit both the data and manifest; report that limit rather than claiming
tamper-proof integrity.

**Alternatives considered**: Language-specific output consumed by common agents,
name-based matching, and treating timestamps as proof of freshness were rejected.
Exact version-control-independent stable IDs and dependency snapshot inputs are part of
the implementation contract tests.

## Write and Consent Boundary

**Decision**: Keep ordinary consumer repository writes under its `architecture/` directory.
Ask the user for each missing tool's installation scope and runtime permissions. If a
host requires MCP configuration elsewhere in the consumer repository, provide explicit
manual instructions or defer until that repository's governance permits the change.

**Rationale**: A general install approval does not override the constitution's repository
boundary. Independent setup may continue when a dependency is blocked; the dependent
capability remains non-ready.

**Alternatives considered**: Automatically editing IDE configuration or a project package
manifest outside `architecture/` was rejected. In particular, APM's normal install may
write target configuration; package installation and later bootstrap execution must be
treated as separate, consented operations. External tool logs and temporary/build outputs
must also be redirected outside the consuming repository or to an approved location; the
older Java PlantUML MCP otherwise writes its log in its current working directory.

## License Selection

**Decision**: Prefer open-source MIT and Apache-2.0 components, but proceed with the core
modeling tools despite the identified weak-copyleft risk. Review exact distributions and
transitive licenses, and confirm obligations before redistribution or modification.
Respect consuming repository policy; do not assume a repository's license applies to
every bundled engine.

**Evidence**: [APM](https://github.com/microsoft/apm/blob/main/LICENSE) is Apache-2.0;
[LikeC4](https://github.com/likec4/likec4/blob/main/LICENSE),
[Roslyn](https://github.com/dotnet/roslyn/blob/main/License.txt), and
[.NET runtime](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) are MIT.
The [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/LICENSE)
package `2.4.1` declares Apache-2.0. The locally restored server lock contains 35
packages whose NuGet metadata declares MIT (33) or Apache-2.0 (2); this does not establish
runtime compatibility. The npm registry declares the candidate LikeC4 and official
PlantUML MCP versions MIT; their bundled and transitive licenses remain unverified:

- `likec4@1.61.1`: `sha512-RYbwrhl2EpwH69r6oL7C3lyDSilX1jcEu4nL6QQD08+XCCff3ZDkhHXvoPAX9h+cKjRNBuF1TMJ2JRLjS981Qw==`;
  registry metadata requires Node.js `>=22.23.3`.
- `@plantuml/mcp-js@0.2.4`: `sha512-Rv45GU9ba/zOHxsR21lNVdqYgXDg0u6ZV62VpM56v4uMdbI/b/e3IzsvBcKzftZtSZr8HtXZIyAs3RFbPHZLxA==`;
  registry metadata does not declare a Node.js engine constraint.

These are registry integrity declarations, not locally verified package downloads.
The official [PlantUML v1.2026.10 release](https://github.com/plantuml/plantuml/releases/tag/v1.2026.10)
lists `plantuml-mit-1.2026.10.jar` with SHA-256
`30a66b81a16127fd3ec560992f31964fe9ae3f1233c614ef4558a4558a21489e`. This is
release metadata; the JAR has not been downloaded, run, or audited for bundled licenses.
PlantUML provides distinct MIT and Apache
distributions; its default JAR is GPL. Exact versions and transitive licenses still need
verification in the implementation environment. The Java runtime must be assessed
separately: [OpenJDK's license](https://openjdk.org/legal/gplv2+ce.html) is GPLv2 with
the Classpath Exception, not MIT or Apache-2.0. An MIT PlantUML JAR does not make that
runtime permissively licensed. The CLI remains pending unless a suitable runtime is
verified or the user explicitly authorizes a license exception.
