---
description: "Implementation tasks for architecture workspace bootstrap"
---

# Tasks: Architecture Workspace Bootstrap

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [bootstrap contract](contracts/bootstrap.md),
[evidence contract](contracts/evidence.md), and [quickstart.md](quickstart.md).

**Tests**: The specification explicitly defines independent tests and measurable acceptance
scenarios. Tests below use synthetic fixtures and should be written before the corresponding
behavior. Package development tests are not consumer fitness functions.

**Format**: `[P]` marks tasks that can run concurrently with other marked tasks in the same
group once their prerequisites are complete. Story labels indicate the acceptance increment.
Paths are relative to the repository root.

## Phase 1: Setup

- [X] T001 Create the versioned APM package skeleton and manifest at `packages/architecture-bootstrap/apm.yml`, including `.apm/agents/`, `.apm/instructions/`, and `.apm/skills/`; declare the package purpose and semver.
- [X] T002 Create the .NET 10 synthetic test project in `tests/ArchitectureBootstrap.Tests/ArchitectureBootstrap.Tests.csproj`; select supported test dependencies and a reproducible dependency lock.
- [X] T003 Create the package README at `packages/architecture-bootstrap/README.md` with asset inventory, supported platforms and package-install versus bootstrap boundaries.

## Phase 2: Foundational Prerequisites

- [X] T004 [P] Define accepted-principle discovery, architecture-only writes, user authorization, evidence citations, and conflict/ADR guidance in `packages/architecture-bootstrap/.apm/instructions/architecture-bootstrap.instructions.md`.
- [X] T005 [P] Create a host-independent synthetic workspace and interaction fixture harness in `tests/ArchitectureBootstrap.Tests/WorkspaceFixture.cs`, including disposable clean, nested, and multi-root workspaces without real source disclosure.
- [X] T006 Define the agent entry point and common workflow interfaces in `packages/architecture-bootstrap/.apm/agents/architecture-bootstrap.agent.md`; establish root selection, user decisions, skill routing, and a per-item outcome contract without assuming optional skills are available.
- [X] T007 Research and pin compatible APM, LikeC4, PlantUML, .NET, Roslyn, MCP SDK, and Java requirements in `packages/architecture-bootstrap/apm.yml` and `packages/architecture-bootstrap/README.md`; record dependency sources, version locks, licenses, and permission requirements without installing consumer tools.

**Checkpoint**: Package boundaries and a synthetic test harness are in place before story work.

## Phase 3: User Story 1 - Scaffold an Architecture Workspace (P1, MVP)

**Goal**: Create the requested scaffold at the confirmed workspace root while preserving
existing content and accepted conventions.

**Independent test**: Bootstrap clean, nested, multi-root, and conflicting synthetic
workspaces; compare the complete directory inventory and authorized assets, and verify
existing files and enclosing repository roots remain unchanged on reruns.

### Tests

- [X] T008 [P] [US1] Add clean/nested/multi-root scaffold and full directory-inventory acceptance tests to `tests/ArchitectureBootstrap.Tests/ScaffoldLayoutTests.cs`, including empty-directory markers and no writes to the enclosing root.
- [X] T009 [P] [US1] Add existing-content, interrupted-rerun, conflicting-vocabulary, missing-value, inaccessible-path, and symlink-escape tests to `tests/ArchitectureBootstrap.Tests/ScaffoldSafetyTests.cs`; assert existing files remain unchanged.

### Implementation

- [X] T010 [P] [US1] Review the user-provided inner reference tree and provenance, then package portable candidate scaffold assets under `packages/architecture-bootstrap/.apm/skills/architecture-scaffold/assets/architecture/`; include the inventory in `specs/001-architecture-bootstrap/spec.md` without treating candidate governance as adopted.
- [X] T011 [P] [US1] Implement confirmed root selection, accepted-source discovery, safe path checks, non-destructive conflict handling, and decisions in `packages/architecture-bootstrap/.apm/skills/architecture-scaffold/SKILL.md`; apply `WorkspaceSelection` and `AdoptionDecision` in [data-model.md](data-model.md#workspace-and-authorization), plus `ScaffoldEntry.path` and `ScaffoldEntry.outcome` in [data-model.md](data-model.md#scaffold-and-readiness).
- [X] T012 [US1] Implement scaffold inventory creation, conditional core-asset adoption, placeholder reporting, and idempotent outcomes in `packages/architecture-bootstrap/.apm/skills/architecture-scaffold/SKILL.md`; use T010's portable assets and preserve existing content.
- [X] T013 [US1] Wire root confirmation, scaffold invocation, and per-asset reporting into `packages/architecture-bootstrap/.apm/agents/architecture-bootstrap.agent.md`; run T008 and T009 against the resulting flow.

## Phase 4: User Story 2 - Prepare Architecture Tooling (P1)

**Goal**: Prepare LikeC4 and PlantUML tools with per-tool scope decisions and report
installation, configuration, and live MCP connectivity separately.

**Independent test**: Exercise already-installed, missing, denied, unavailable, and
disconnected tools with synthetic host interactions; confirm independent setup continues
and user start/extension prompts accurately describe each result.

### Tests

- [X] T014 [P] [US2] Add per-tool scope, declined installation, reuse, unavailable dependency, and independent-continuation tests to `tests/ArchitectureBootstrap.Tests/ToolPreparationTests.cs`.
- [X] T015 [P] [US2] Add installed/configured/disconnected/live MCP and known/unknown IDE guidance tests to `tests/ArchitectureBootstrap.Tests/ToolReadinessTests.cs`; readiness must not imply rendering support.

### Implementation

- [X] T016 [P] [US2] Document per-tool consent, approved sources, local versus machine scope, permission failures, manual MCP registration, and independent continuation in `packages/architecture-bootstrap/.apm/skills/architecture-tooling/SKILL.md`; apply `InstallDecision` in [data-model.md](data-model.md#workspace-and-authorization) and `ToolReadiness.outcome` in [data-model.md](data-model.md#scaffold-and-readiness).
- [X] T017 [P] [US2] Declare vetted LikeC4 and PlantUML MCP dependencies and their trust requirements in `packages/architecture-bootstrap/apm.yml`; retain separate CLI dependencies and do not silently download or bypass APM approval.
- [X] T018 [US2] Add reusable installed/configured/running checks, user-start and IDE-extension prompts, and safe log locations to `packages/architecture-bootstrap/.apm/skills/architecture-tooling/SKILL.md`; use a live MCP handshake for reachability and do not require rendering checks for bootstrap.
- [X] T019 [US2] Add LikeC4 CLI/MCP and permissively licensed PlantUML CLI/MCP setup procedures to `packages/architecture-bootstrap/.apm/skills/architecture-tooling/SKILL.md`; distinguish live connection from rendering verification and do not install IDE extensions.
- [X] T020 [US2] Integrate tooling invocation and per-component outcomes into `packages/architecture-bootstrap/.apm/agents/architecture-bootstrap.agent.md` after T013; run T014 and T015 independently of the .NET adapter.

## Phase 5: User Story 3 - Prepare Code Evidence Extraction (P1)

**Goal**: Detect supported and unsupported code, prepare the authorized .NET Roslyn MCP,
and produce a shared neutral evidence bundle only on explicit extraction.

**Independent test**: Use empty, .NET, unsupported, and mixed synthetic workspaces;
verify cited detection, preparation and connectivity outcomes, and a representative
versioned evidence bundle with honest completeness and omissions.

### Tests

- [X] T021 [P] [US3] Add empty, ambiguous, unsupported, .NET, and mixed-stack detection fixtures to `tests/ArchitectureBootstrap.Tests/StackDetectionTests.cs`, asserting cited evidence and no unrelated extractor installation.
- [X] T022 [P] [US3] Add shared synthetic contract fixtures in `tests/ArchitectureBootstrap.Tests/EvidenceConformanceTests.cs` for cross-module and multi-build-unit graphs, unresolved references, partial scopes, deterministic graph facts, schema/reference/path validation, and no fabricated relationships.
- [X] T023 [P] [US3] Add stale, newly added input, changed evidence, missing manifest, unverifiable dependency, interrupted publication, and conflicting user-file tests to `tests/ArchitectureBootstrap.Tests/EvidenceLifecycleTests.cs`.
- [X] T024 [P] [US3] Add trusted/untrusted workspace, explicit extraction approval, MCP unavailable, paginated results, failed project loading, cancellation, and partial-analysis tests to `tests/ArchitectureBootstrap.Tests/RoslynAdapterTests.cs`.

### Implementation

- [X] T025 [P] [US3] Implement scope-limited stack detection and adapter routing in `packages/architecture-bootstrap/.apm/skills/architecture-tooling/SKILL.md` after T019; follow `DetectionResult.confidence` in [data-model.md](data-model.md#scaffold-and-readiness) and distinguish no code from unknown code.
- [X] T026 [P] [US3] Create the pinned .NET 10 Roslyn MCP project at `packages/architecture-bootstrap/.apm/skills/dotnet-architecture-evidence/server/ArchitectureEvidenceMcp.csproj`, with reproducible dependencies, package-local deployment, and stdio transport.
- [X] T027 [US3] Implement bounded, paginated Roslyn project/symbol/dependency extraction in `packages/architecture-bootstrap/.apm/skills/dotnet-architecture-evidence/server/Program.cs`; require trusted workspace and explicit project-evaluation approval, control outputs, expose diagnostics and omissions, and stop if a compliant evaluation is impossible.
- [X] T028 [US3] Implement .NET MCP preparation, connectivity checks, trust/consent, and explicit extraction routing in `packages/architecture-bootstrap/.apm/skills/dotnet-architecture-evidence/SKILL.md`; report unsupported frameworks and SDK/load failures without inference.
- [X] T029 [US3] Implement neutral bundle serialization and validation in `packages/architecture-bootstrap/.apm/skills/dotnet-architecture-evidence/server/EvidenceBundle.cs`, using [data-model.md](data-model.md#shared-evidence-bundle) for `EvidenceBundle.schemaVersion`, `EvidenceBundle.scope`, `EvidenceBundle.producer`, `EvidenceBundle.inputs`, and `EvidenceBundle.generatedAt`; keep raw Roslyn output adapter-internal.
- [X] T030 [US3] Implement neutral graph conversion, deterministic IDs, citations, references, and a documented versioned kind vocabulary in `packages/architecture-bootstrap/.apm/skills/dotnet-architecture-evidence/server/EvidenceGraph.cs`, using [data-model.md](data-model.md#shared-evidence-bundle) for `EvidenceBundle.buildUnits`, `EvidenceBundle.artifacts`, `EvidenceBundle.modules`, `EvidenceBundle.symbols`, and `EvidenceBundle.dependencies`.
- [X] T031 [US3] Implement explicit diagnostics and completeness handling in `packages/architecture-bootstrap/.apm/skills/dotnet-architecture-evidence/server/EvidenceGraph.cs`, using [data-model.md](data-model.md#shared-evidence-bundle) for `EvidenceBundle.omissions` and `EvidenceBundle.completeness`; failures must not produce success-shaped empty graphs.
- [X] T032 [US3] Implement manifest validation, input membership and digest freshness, safe path checking, and interruption-safe publication in `packages/architecture-bootstrap/.apm/skills/dotnet-architecture-evidence/server/EvidenceManifest.cs` according to `EvidenceManifest` in [data-model.md](data-model.md#shared-evidence-bundle) and [evidence contract](contracts/evidence.md); preserve conflicting or edited files and disclose digest limitations.
- [X] T033 [US3] Declare the package-owned Roslyn MCP and its approval/deployment requirements in `packages/architecture-bootstrap/apm.yml`; document how the installed skill locates its server without depending on the source checkout.
- [X] T034 [US3] Integrate stack-specific preparation and explicit extraction routing into `packages/architecture-bootstrap/.apm/agents/architecture-bootstrap.agent.md` after T020; run T021 through T024 and ensure common orchestration consumes only neutral evidence.

## Phase 6: User Story 4 - Understand and Control the Outcome (P2)

**Goal**: Present actions before execution and produce complete, actionable outcomes for
partial, denied, ambiguous, and successful bootstrap runs.

**Independent test**: In a synthetic workspace, decline a tool install, choose among
ambiguous roots, and rerun partial setup; verify no unauthorized action occurs and each
non-ready item includes its reason, affected capability, and next step.

### Tests

- [X] T035 [P] [US4] Add ambiguous-root, declined-permission, denied-install, and partial-rerun interaction tests to `tests/ArchitectureBootstrap.Tests/AuthorizationFlowTests.cs`.
- [X] T036 [P] [US4] Add report completeness and state tests to `tests/ArchitectureBootstrap.Tests/BootstrapReportTests.cs`, covering every asset, detected stack, tool, MCP, diagnostic, and manual action.

### Implementation

- [X] T037 [P] [US4] Define the proposed-action and final report format in `packages/architecture-bootstrap/.apm/skills/architecture-tooling/references/bootstrap-report.md`, covering `ScaffoldEntry` and `ToolReadiness` in [data-model.md](data-model.md#scaffold-and-readiness) and the [bootstrap contract](contracts/bootstrap.md).
- [X] T038 [US4] Integrate confirmation and complete per-item reporting in `packages/architecture-bootstrap/.apm/agents/architecture-bootstrap.agent.md` after T013, T020, T034, and T037; stop dependent actions after denial while continuing independent work.
- [X] T039 [US4] Document handling of proposed out-of-boundary changes, permission denial, MCP start/restart, and IDE-specific or generic next steps in `packages/architecture-bootstrap/README.md`; run T035 and T036.

## Phase 7: Polish and Cross-Cutting Validation

- [X] T040 [P] Add a disposable APM installation/hoisting smoke test to `tests/ArchitectureBootstrap.Tests/PackageInstallationTests.cs`; verify agent, instructions, skill assets, and Roslyn server survive installation and report missing APM or withheld trust as unverified, not passed.
- [X] T041 [P] Document implemented constitution principles, package assets, pinned dependencies and licenses, supported runtime/host matrix, evidence limits, PlantUML distribution differences, and known divergences in `packages/architecture-bootstrap/README.md`.
- [ ] T042 Verify each story's acceptance criteria, run the focused test project and approved live host smoke checks from `specs/001-architecture-bootstrap/quickstart.md`, and update that guide with actual commands and results-dependent prerequisites.
- [ ] T043 Verify package deployment and all consumer write boundaries using isolated fixtures in `tests/ArchitectureBootstrap.Tests/PackageInstallationTests.cs`; resolve failures, report unverified operating systems and unavailable optional tools, and do not claim a skipped test passed.

## Dependencies and Execution Order

```text
Phase 1 -> Phase 2 -> US1 (MVP)
                   -> US2 tooling skill ----\
                   -> US3 adapter/detection ---> US4 reporting -> Phase 7
US1 agent integration T013 -> US2 agent integration T020 -> US3 agent integration T034 -> US4 T038
```

US1, US2, and US3 have independently testable skill/server work after the foundation;
their changes to the shared agent and manifest must be integrated in the stated order.
T025 also follows T019 because both edit the tooling skill; T033 follows T017 because
both edit the manifest.
US4 validates the combined workflow and depends on those integrations. Within each phase,
write tests first and implement the listed behavior before running its acceptance checks.

## Parallel Opportunities

- **US1**: T008 and T009 can be written together; after tests, T010 and T011 touch separate assets.
- **US2**: T014 and T015 can be written together; T016 and T017 touch the skill and manifest separately.
- **US3**: T021-T024 are independent test files; T025 and T026 separately implement detection and initialize the server.
- **US4**: T035 and T036 are independent test files; T037 defines the report contract without editing the shared agent.
- **Cross-cutting**: T040 and T041 touch separate files; T042-T043 follow the implemented stories and smoke-test setup.

## Implementation Strategy

1. Complete setup and foundation, then deliver US1 alone as the scaffold MVP and verify its
   clean, nested, conflict, and rerun cases.
2. Deliver US2 and US3 independently at the skill/server level, sequencing integration into
   the common agent and manifest. Continue to treat inaccessible MCPs as non-ready.
3. Add US4's combined action/reporting experience, then perform package hoisting and
   end-to-end checks. Never claim cross-platform or live-tool validation that was not run.
