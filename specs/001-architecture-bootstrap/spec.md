# Feature Specification: Architecture Workspace Bootstrap

**Feature Branch**: `001-architecture-bootstrap`

**Created**: 2026-12-13

**Status**: Draft

**Input**: Create a scaffolding agent, supporting skills, and instructions that prepare a
consuming workspace for architecture documentation and code-derived evidence.

## Clarifications

### Session 2026-12-13

- Q: When a required tool is missing, how should the bootstrap agent choose where to install
  it? → A: Ask the user to choose the installation scope for each tool.
- Q: If one required tool cannot be installed or started, should bootstrap continue preparing
  the other independent parts of the workspace? → A: Continue independent setup and report
  the blocked tool.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Scaffold an Architecture Workspace (Priority: P1)

A developer asks the bootstrap agent to prepare the workspace where the package is
installed. The agent identifies the intended workspace root, establishes the requested
architecture directory structure, and prepares applicable core assets without replacing
existing architecture decisions.

**Why this priority**: A predictable, safe home for architecture artifacts is the foundation
for all subsequent package workflows.

**Independent Test**: Run the agent against a clean workspace and a workspace with existing
architecture content. Compare the resulting structure and preserved files against the
requested scaffold and the user's decisions.

**Acceptance Scenarios**:

1. **Given** a clean, confirmed workspace root, **When** the user requests bootstrap,
   **Then** the agent creates the architecture directories and applicable core assets under
   that root and reports what it created.
2. **Given** a workspace rooted inside a larger repository, **When** the package is installed
   for that workspace, **Then** the agent places `architecture/` at the confirmed workspace
   root rather than automatically using the enclosing repository root.
3. **Given** an existing architecture file, vocabulary, or conflicting convention, **When**
   bootstrap encounters it, **Then** the agent preserves it, reports the conflict, and
   obtains the user's decision before changing or introducing conflicting content.
4. **Given** a workspace with accepted principles or architecture documentation, **When**
   the agent prepares core assets, **Then** it follows those sources and does not present
   unadopted architectural conventions as accepted requirements.
5. **Given** a completed scaffold, **When** the user runs bootstrap again, **Then** the
   agent reports existing and newly created assets without overwriting user content.

---

### User Story 2 - Prepare Architecture Tooling (Priority: P1)

A developer wants to work with LikeC4 and PlantUML and asks the agent to prepare the
required modeling tools and MCP integrations for the selected workspace.

**Why this priority**: The scaffold must be usable for the architecture formats requested by
the user, not merely contain empty folders.

**Independent Test**: Run bootstrap in environments with the required tools already
available, missing, and unavailable; verify the reported readiness and user prompts.

**Acceptance Scenarios**:

1. **Given** missing required LikeC4 or PlantUML tooling or MCP integrations, **When**
   bootstrap runs and the user approves any required installation or configuration,
   **Then** it prepares the missing components and checks their availability.
2. **Given** already available compatible tooling, **When** bootstrap runs, **Then** it
   reuses the tooling and reports its readiness rather than reinstalling it.
3. **Given** tool preparation has completed or requires user action, **When** the agent
   reports the outcome, **Then** it prompts the user to start the applicable MCPs and to
   install any needed IDE extensions, with instructions appropriate to the detected IDE
   when known.
4. **Given** a tool cannot be installed, started, or verified, **When** bootstrap reports
   results, **Then** it continues independent setup, identifies the component, reason, and
   actionable remediation, and does not claim that component is ready.
5. **Given** a required tool is missing, **When** installation locations are available,
   **Then** the agent asks the user to choose the scope for that tool before installing it.
   If the user does not choose, the agent leaves installation pending.

---

### User Story 3 - Prepare Code Evidence Extraction (Priority: P1)

A developer bootstrapping a workspace that already contains code wants the agent to detect
its technology stacks and prepare an appropriate extraction capability. For .NET code,
the first supported adapter uses a Roslyn-based AST MCP.

**Why this priority**: Existing projects need a reliable route from implementation facts to
architecture documentation without making downstream workflows language-specific.

**Independent Test**: Run bootstrap against an existing .NET workspace, an empty workspace,
and a workspace containing an unsupported stack. Verify detection, preparation, and the
reported next steps for each.

**Acceptance Scenarios**:

1. **Given** an existing .NET codebase is detected, **When** the user authorizes the
   required tool setup, **Then** the agent prepares and verifies the Roslyn AST MCP and
   identifies the .NET extraction adapter to use.
2. **Given** a workspace without existing code, **When** bootstrap runs, **Then** the agent
   reports that code extraction is not yet applicable and does not install a stack-specific
   extractor solely on a guess.
3. **Given** detected code in an unsupported language, **When** bootstrap runs, **Then** it
   reports the unsupported stack and does not claim that extraction is ready for that code.
4. **Given** a mixed-stack workspace, **When** bootstrap runs, **Then** it reports each
   detected stack and prepares only supported, authorized adapters; unsupported portions
   remain explicitly identified.
5. **Given** an available .NET adapter and a representative codebase, **When** extraction
   is requested, **Then** it produces shared, versioned, language-neutral evidence for
   downstream architecture workflows and identifies any scope it could not analyze.

---

### User Story 4 - Understand and Control the Outcome (Priority: P2)

A developer needs to know what bootstrap will change, what is ready, and what remains
blocked before using the workspace for architecture work.

**Why this priority**: Explicit scope and outcomes prevent setup from imposing architecture
rules or hiding incomplete preparation.

**Independent Test**: Decline a proposed installation, provide an ambiguous workspace, and
rerun a partially completed setup; check that each case yields actionable and accurate
results without unauthorized changes.

**Acceptance Scenarios**:

1. **Given** more than one plausible workspace root, **When** bootstrap cannot identify the
   intended root, **Then** it asks the user to select one before creating assets.
2. **Given** an installation or configuration requires permission, **When** the user
   declines, **Then** the agent leaves that action unperformed and reports its effect on
   readiness.
3. **Given** partial setup, **When** bootstrap finishes, **Then** it distinguishes ready,
   pending user action, unsupported, and failed items and gives next steps for each
   non-ready item.

### Edge Cases

- The supplied reference contains an outer container directory and an inner `architecture/`
  directory; only the inner tree is the scaffold to place beneath the selected root.
- The IDE has multiple workspace folders, the package is installed at a different level from
  the repository root, or the selected root is not writable.
- Existing architecture content uses another vocabulary, format, directory, or gate
  registry; bootstrap must not silently duplicate, replace, or adopt it.
- The reference includes project-name and ownership placeholders; missing values must not
  be invented or presented as confirmed facts.
- A tool is installed but incompatible, unavailable to the active agent, blocked by local
  policy, requires a restart, or cannot be verified until its MCP is started.
- Language detection is ambiguous, code exists without recognizable project markers, or a
  workspace contains both supported and unsupported code.
- A generated evidence file is missing, stale, incomplete, or manually edited; the agent
  must report the condition instead of treating it as reliable evidence.
- Setup is interrupted or rerun after partial completion; existing content is preserved
  and incomplete steps are reported.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The feature MUST provide an architecture bootstrap agent, supporting skills,
  and instructions as APM-compliant package assets.
- **FR-002**: The agent MUST determine the package's intended workspace root from available
  workspace and installation context and ask the user to select a root if it is ambiguous.
- **FR-003**: The agent MUST prepare the scaffold beneath `architecture/` at the confirmed
  workspace root, including the directories and core asset roles in the Scaffold Inventory
  below.
- **FR-004**: The agent MUST preserve existing files and directories, reuse compatible
  content, and ask before resolving conflicts; a rerun MUST NOT overwrite existing content.
- **FR-005**: The agent MUST treat the consuming repository's accepted principles,
  specifications, architecture documentation, and ADRs as authoritative and MUST report
  conflicts or unresolved decisions rather than infer an architectural requirement.
- **FR-006**: The agent MUST NOT introduce the reference's opinionated vocabulary,
  architecture style, gate registry, or other governance as accepted repository policy
  unless already adopted or explicitly authorized. It MUST NOT silently replace or fork an
  existing vocabulary or registry.
- **FR-007**: Core assets MUST be selected and populated using confirmed workspace context
  and adoption decisions; unresolved identity, ownership, or other unknown values MUST be
  reported for user input rather than invented.
- **FR-008**: The agent MUST inspect availability and compatibility of the LikeC4 and
  PlantUML capabilities, their required command-line tooling where applicable, and their
  MCP integrations; it MUST prepare missing required components subject to necessary user
  and environment permissions.
- **FR-008a**: Before installing each missing tool, the agent MUST ask the user to choose
  its installation scope and explain the effects of the available scopes. If no choice is
  made, installation MUST remain pending. A scope choice MUST NOT override repository
  principles or other required permissions.
- **FR-009**: The agent MUST verify available capabilities and report separately components
  that are installed, configured, reachable, pending a start or restart, unavailable, or
  failed. Installation alone MUST NOT be reported as a successful live connection.
- **FR-010**: The agent MUST prompt the user to start applicable MCPs and install needed IDE
  extensions, identify IDE-specific instructions when the IDE is known, and provide
  general next steps when it is not. Automatic IDE extension installation is out of scope.
- **FR-011**: The agent MUST detect existing code and identifiable technology stacks from
  workspace evidence, cite the evidence used, and distinguish no code, unsupported stacks,
  and uncertain detection.
- **FR-012**: For detected .NET code, the agent MUST use a .NET-specific adapter skill to
  prepare a Roslyn-based AST MCP, subject to necessary permissions, and report whether it
  can be reached.
- **FR-013**: The agent MUST report unsupported or ambiguous stacks without installing an
  unrelated adapter or claiming their extraction is available. In a mixed-stack workspace,
  it MUST report readiness separately for each detected stack.
- **FR-014**: The .NET adapter MUST provide a way to extract code facts using deterministic
  tools and convert tool output into shared, versioned, language-neutral evidence before
  other agents, skills, prompts, instructions, or hooks consume it.
- **FR-015**: The shared evidence MUST represent applicable concepts including build unit,
  artifact, module, symbol, and dependency, identify analyzed scope and omissions, and
  allow downstream consumers to work without interpreting language-specific raw output.
- **FR-016**: Language-specific behavior MUST remain within adapter skills. The design MUST
  permit later language adapters to use the same evidence contract and conformance fixtures
  without changing language-agnostic orchestration.
- **FR-017**: The agent MUST check required live tools and MCPs before using them. If a
  required capability is unavailable, it MUST stop the dependent action, report remediation,
  and MUST NOT substitute inferred facts. It MUST continue setup that does not depend on
  the unavailable capability.
- **FR-018**: Generated evidence MUST be treated as read-only; evidence detected as
  manually edited, invalid, stale, or incomplete MUST be reported and MUST NOT be
  represented as reliable, complete evidence.
- **FR-019**: The agent MUST summarize created, reused, pending, unsupported, and failed
  assets and tool capabilities, including user actions needed to proceed.
- **FR-020**: In a consuming workspace, ordinary file changes MUST remain within its
  `architecture/` documentation boundary. Any required setup outside that boundary MUST be
  explicitly presented for user authorization and MUST NOT override accepted repository
  principles. Bootstrap MUST NOT modify application source code.
- **FR-021**: Fitness functions and other functional tests MUST NOT be created unless their
  creation is authorized by the user or an accepted development principle; the scaffold
  MUST NOT invent gate IDs or enforcement claims.
- **FR-022**: Package documentation MUST identify the principles its assets implement,
  declared dependencies, and known divergences, including any limitations of the first
  supported adapter.

### Scaffold Inventory

The user-provided reference's inner `architecture/` directory defines the initial layout:

```text
architecture/
  adrs/
  baseline/
  flows/
    l4/
  generated/
  governance/
    nfr-baselines.yml
    traceability.yml
  guides/
    folder-structure.md
  model/
    c3-components/
    l4/
    specification.c4
  patterns/
  likec4.config.json
```

The directories provide places for decisions, accepted baselines, flows, generated
evidence, governance, guidance, models, and reusable patterns. Empty-directory markers
are included where needed to retain otherwise empty directories. The listed reference files
are candidate core assets, not automatic authorization to adopt their contents:

- The modeling configuration is prepared with confirmed workspace values.
- The guide is adapted to the confirmed workspace and repository decisions.
- The modeling vocabulary is introduced only when its specific semantics are adopted or
  expressly authorized, without replacing an existing vocabulary.
- Governance and traceability assets are introduced only when their semantics are adopted
  or expressly authorized; no gate or baseline is invented.

### Key Entities

- **Workspace root**: The user-confirmed root for package assets, potentially nested in a
  larger repository.
- **Architecture scaffold**: The requested directories and authorized core documentation,
  configuration, vocabulary, and governance assets.
- **Tool readiness**: A component's installation, configuration, live availability, and
  outstanding user action.
- **Language adapter**: A stack-specific capability that prepares extraction tooling and
  produces shared evidence.
- **Architecture evidence**: Versioned, language-neutral, tool-generated facts, their
  analyzed scope, and any reported omissions or validity problems.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In acceptance tests for a clean root and a nested workspace root, all
  requested scaffold directories appear under the confirmed root, with no scaffold
  created at the enclosing repository root unless it is the confirmed root.
- **SC-002**: In all tested rerun and conflict scenarios, existing user files remain
  unchanged until the user explicitly authorizes a resolution.
- **SC-003**: For every required modeling component in the test matrix, the outcome
  identifies either verified readiness or a specific pending, unsupported, or failed state
  with an actionable next step.
- **SC-004**: In test workspaces containing supported code, no code, unsupported code, and
  mixed code, all detected stacks and unsupported or uncertain portions are reported
  correctly.
- **SC-005**: A representative supported existing workspace produces evidence that passes
  the shared contract's conformance checks, identifies its analysis scope, and can be
  consumed without language-specific interpretation.
- **SC-006**: In all tested authorization and unavailable-tool scenarios, no denied
  installation, unauthorized governance adoption, or unsupported extraction is reported
  as completed.
- **SC-007**: A developer reviewing a bootstrap report can identify all pending manual
  actions and their affected capabilities without inspecting setup logs.

## Assumptions

- This feature specifies the bootstrap capability; creating its package assets and
  installing tools in a consuming workspace are implementation work for later phases.
- The selected workspace root is the package installation target, not necessarily the
  enclosing repository root. Ambiguous multi-root situations require user selection.
- LikeC4 and PlantUML are requested capabilities; adopting an opinionated modeling vocabulary
  or governance framework is a separate decision.
- A suitable Roslyn-based MCP and the exact installation, startup, compatibility, and
  verification procedures will be evaluated during planning; availability is not assumed.
- TypeScript, Java, Python, and other language-specific extraction adapters are future work;
  unsupported stacks are reported rather than silently ignored.
- The shared evidence contract and conformance fixtures must accommodate later adapters;
  the constitution's unresolved evidence-field TODO remains a design input, not a license
  to invent accepted architectural facts.
- Full architecture discovery, diagram generation from extracted facts, fitness-function
  creation, and IDE extension installation are outside this bootstrap feature.
