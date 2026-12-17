# Implementation Plan: Architecture Workspace Bootstrap

**Branch**: `001-architecture-bootstrap` | **Date**: 2026-12-13 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from [spec.md](spec.md)

## Summary

Deliver one APM package containing an orchestration agent, generic scaffold and tool-setup
skills, a .NET-specific evidence adapter, and repository-respecting instructions. The
agent resolves a confirmed workspace, creates only authorized architecture assets,
prepares independently scoped tools, and reports verified readiness. The .NET adapter
uses a package-owned Roslyn MCP to export versioned neutral evidence. LikeC4 and
PlantUML MCP selection remains pending review of their Graphviz-based dependencies;
the MIT PlantUML CLI also needs a separately reviewed Java runtime. The
[research](research.md) records evidence and limitations.

## Technical Context

**Language/Version**: Markdown and YAML for APM primitives; C# on .NET 10 LTS for the
package-owned Roslyn MCP, adapter, and test harness. A consumer's analyzed target frameworks
are distinct from the MCP runtime and may require their own installed SDKs.

**Primary Dependencies**: APM; candidate LikeC4 CLI/MCP and PlantUML CLI/MCP; Node.js;
a Java runtime for the CLI JAR; .NET 10 SDK/runtime; Roslyn workspace APIs and the MCP
C# SDK. Pin exact supported versions and hashes and review all direct, bundled, and
transitive licenses before selection. Graphviz-based candidates remain pending.

**Storage**: `architecture/` documentation and versioned generated evidence in the
confirmed consumer workspace; no database. Installation scope is chosen per tool.

**Testing**: .NET unit/contract tests and isolated integration fixtures; APM package
installation/hoisting tests; synthetic MCP protocol fakes and live opt-in smoke tests.
No tests analyze or transmit a real consumer's source to an external service.

**Target Platform**: Windows, Linux, and macOS, with portable agent guidance and stdio MCP;
all three require verification in their respective environments before support is claimed.
Unsupported environments fail with remediation.

**Project Type**: APM agent/skill package with a local, read-only Roslyn evidence MCP.

**Performance Goals**: No unsupported time guarantee; record elapsed time on synthetic
small and multi-project fixtures and report incomplete/timeout results explicitly.

**Constraints**: Preserve consumer files and accepted principles; no application-source
writes, implicit package governance, silent installation, or bypass of tool permissions.
Use local analysis, deterministic output, explicit scope, and no fabricated evidence.

**Scale/Scope**: One confirmed workspace per invocation; mixed stacks reported; .NET is the
only extraction adapter in this feature. Large workspaces require bounded operation,
progress, cancellation, and explicit partial coverage, not an unmeasured completeness
claim.

## Constitution Check

| Gate | Before research | After design |
|---|---|---|
| I: Neutral orchestration, deterministic adapters | Pass | Pass: common agent consumes only versioned neutral evidence; C#/Roslyn behavior stays in the .NET adapter and its local MCP. Shared conformance fixtures define future adapters. |
| II: Evidence over inference | Pass | Pass: MCP capability and connection checks, scoped citations, input and output digests, explicit omissions and fail-closed freshness checks. Hashes are not presented as tamper-proof. |
| III and VII: Consumer authority and bounded writes | Pass | Pass: scope/adoption choices are explicit; no silent vocabulary or gate adoption; ordinary consumer repository writes stay under `architecture/`. Configuration outside that boundary is manual or governed separately. |
| IV: Opt-in traceability | Pass | Pass: no gate IDs or enforcement are invented; registry templates require adoption. |
| V: User-controlled ADRs | Pass | Pass: conflicts are reported; no ADR requirement or architecture change is imposed. |
| VI: Feedback and tests | Pass | Pass: no consumer fitness functions or functional tests are generated without authorization. Package development tests use synthetic fixtures in this repository. |
| Delivery: APM packaging and dependency declarations | Pass | Pass conditional on an integration test proving the package's declared MCP resources and bundled server are deployed without violating APM approval or consumer write boundaries. |

No constitutional violation is authorized. The constitution's `EVIDENCE_FIELDS` TODO is
not changed: [data-model.md](data-model.md) proposes a feature contract, not an amendment
to repository-wide governance.

## Project Structure

### Documentation (this feature)

```text
specs/001-architecture-bootstrap/
  spec.md
  plan.md
  research.md
  data-model.md
  contracts/
    bootstrap.md
    evidence.md
  quickstart.md
  checklists/requirements.md
```

### Source Code (repository root)

```text
packages/architecture-bootstrap/
  apm.yml
  README.md
  .apm/
    agents/architecture-bootstrap.agent.md
    instructions/architecture-bootstrap.instructions.md
    skills/
      architecture-scaffold/
        SKILL.md
        assets/architecture/       # curated reference templates
      architecture-tooling/
        SKILL.md
      dotnet-architecture-evidence/
        SKILL.md
        server/                    # Roslyn MCP and adapter-specific support
tests/
  ArchitectureBootstrap.Tests/    # synthetic contract, integration, and package tests
```

**Structure Decision**: One cohesive independently versioned APM package, with language
specific extraction confined to one skill and its server. The first implementation must
prove APM preserves the skill's companion assets after hoisting; do not assume a repository
source path exists in an installed package. The user-provided reference scaffold is copied
into package-owned assets only after reviewing its contents and license/provenance; the
runtime chooses candidate files according to adoption and conflict decisions.

## Phase 0: Research Decisions

See [research.md](research.md) for primary sources, rejected alternatives, and the explicit
PlantUML distribution licenses and external Roslyn-server limitations. A package-owned stdio MCP is chosen
rather than claiming the inspected community server can export a complete graph.

## Phase 1: Design

1. Implement the bootstrap and adapter contracts in [contracts/bootstrap.md](contracts/bootstrap.md).
   Resolve root and accepted intent first, perform non-destructive scaffold actions, then
   prepare each tool only after its scope choice and runtime authorization.
2. Select LikeC4 and PlantUML integrations only after licensing review, including
   bundled Graphviz and the separate MIT PlantUML CLI's Java runtime. Verify transport
   by a real MCP handshake; never equate installation
   or a running process with a usable connection or assume untested features work.
3. Implement a local Roslyn MCP exposing bounded, structured, read-only extraction. The
   .NET adapter translates its output into the [neutral evidence contract](contracts/evidence.md),
   snapshots inputs and integrity data, and reports load failures and omitted scope.
   Project evaluation may execute build logic: require workspace trust and explicit
   informed consent; do not claim that loading is intrinsically sandboxed or side-effect-free.
   The user approved an optional Docker prerequisite for project-aware evaluation; do not
   install it automatically. Evaluation must fail closed when a verified local isolation
   boundary is unavailable. Pin and verify the image, prevent remote-daemon source
   disclosure, bound execution and output, and clean up containers on cancellation. This
   decision does not make the existing partial prototype project-aware.
4. Declare external package and MCP dependencies in `apm.yml`; respect APM approval and
   policy. Where registration would modify a consumer repository outside `architecture/`,
   provide user-executed instructions instead of writing configuration.
5. Test clean/nested/multi-root workspaces, pre-existing conflicting assets, install
   choices and denial, partial failure, unsupported/mixed stacks, real and fake MCP
   availability, deterministic graph facts, invalid/edited/stale evidence, and
   APM asset delivery. Validate with [quickstart.md](quickstart.md).

## Complexity Tracking

No constitutional exceptions are proposed. A package-owned Roslyn MCP is necessary because
the inspected community candidate truncates graph-relevant results and does not provide a
verifiable complete structured export; a generic orchestration agent cannot compensate by
inferring the missing facts.
