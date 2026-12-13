<!--
Sync Impact Report
Version: 3.0.0 -> 3.0.0 (initial import of the supplied constitution)
Modified principles: None; seven supplied principles retained.
Added sections: Purpose and Scope; Core Principles; What Every Package Asset Must Carry;
  Artifact Model and Change Flow; Delivery Constraints; Governance.
Removed sections: None.
Follow-up TODO: Define which fields generated evidence MUST record.
-->

# arch-for-agents Constitution

## Purpose and Scope

arch-for-agents is a collection of APM (Agent Package Manager) packages containing agents,
skills, instructions, prompts, and hooks. Development agents in consuming repositories use
them to build good software that stays within its architecture.

This constitution defines how package assets MUST behave in consuming repositories. Assets
MUST complement the consuming repository's accepted principles and MUST NOT impose
architectural standards the repository has not adopted.

- This constitution is not the process for authoring the packages themselves.
- A principle is met when a package asset makes consuming agents act on it, through guidance
  or enforcement, not merely when this repository's maintainers follow it.
- When a consuming repository has adopted the relevant practices, packages can provide
  feedforward guides and feedback signals, such as fitness functions when their creation is
  authorized.
- A consuming repository's accepted development principles and SDD specifications govern
  its intended behavior and architecture. Package assets help agents apply those decisions;
  they do not replace or silently expand them.

## Core Principles

### I. Language-Agnostic Guidance, Deterministic Language Adapters

- Package assets MUST guide and check development agents in the same way in every supported
  language. Supported languages are C#, Java, Python, and TypeScript; more, such as Rust,
  may be added later.
- Language-specific logic MUST be confined to adapter skills. Adapters use deterministic,
  computational tools for one language, such as compiler APIs, semantic analyzers, and
  build-system readers.
- Adapter output MUST be converted immediately into shared, versioned, language-neutral
  evidence. Agents, instructions, prompts, hooks, and language-agnostic skills MUST consume
  only that evidence, never raw output from a language tool.
- Shared evidence MUST describe object-oriented and scripting languages with neutral concepts
  such as build unit, artifact, module, symbol, and dependency. Supporting a construct that
  only some languages have, such as classes, MUST NOT require language-specific orchestration.
- Adding a language MUST require only a new adapter that passes shared conformance fixtures.
  Orchestration MUST NOT change.

Rationale: Deterministic tools give consuming agents more accurate facts for fewer tokens
than inference. One shared form keeps agent behavior consistent across languages.

### II. Evidence Over Inference

- Package skills MUST compute facts that can be computed, including dependencies, symbols,
  routes, configuration values, and cycles, with scripts or tools. They MUST NOT leave
  consuming agents to infer those facts.
- Package agents and instructions MUST require consuming agents to cite evidence for every
  architectural claim: an artifact path and key, a tool result, or an MCP call made in the
  same session.
- Skills that depend on a live tool or MCP server MUST check availability first. If it is
  unavailable, they MUST stop with remediation steps and MUST NOT fall back to recall.
- TODO(EVIDENCE_FIELDS): Define which fields package-generated evidence MUST record; the
  supplied principle did not specify them.
- Packages MUST treat generated evidence as read-only and MUST flag it as invalid if it was
  edited by hand.
- When evidence is missing or ambiguous, package assets MUST make consuming agents report the
  gap instead of filling it with plausible content. A name match alone is never evidence.

Rationale: Guides and signals are only as trustworthy as the evidence beneath them.

### III. Repository-Defined Architecture Intent

- Package assets MUST use architectural constraints only when established by the consuming
  repository's accepted development principles, SDD specifications, architecture
  documentation, or accepted ADRs.
- Assets MUST NOT require ADL, C4, LikeC4, PlantUML, a gate registry, fitness functions, or
  a particular architecture style unless the consuming repository has adopted that
  requirement or the user explicitly authorizes it.
- When the repository has adopted architecture artifacts, agents MUST check relevant work
  against them and report conflicts. They MUST NOT silently redefine documented intent.
- Package-owned vocabulary or artifacts MUST be introduced into a consuming repository only
  when its principles or the user authorize that adoption. Existing repository vocabulary
  MUST NOT be silently replaced or forked.

Rationale: Reusable tooling must operationalize a repository's own architecture, not
prescribe one.

### IV. Opt-In Guide-to-Signal Traceability

- When a consuming repository has authorized fitness functions and registered gates, each
  fitness function MUST trace to the accepted guide rule, element, or relationship it checks.
- In an adopted gate system, every enforceable constraint MUST identify its enforcing gates
  or be explicitly reported as unenforced. Fitness-function output MUST cite the applicable
  guide and rationale so an agent can understand a failure.
- Package assets MUST NOT invent gate IDs or require a gate registry where the repository has
  not adopted one.

Rationale: When feedback signals are authorized, their relationship to accepted guidance
must be clear and verifiable.

### V. User-Controlled ADRs for Architecture Divergence

- Package assets MUST NOT silently change accepted architectural intent. When proposed work
  conflicts with documented intent, agents MUST report the conflict and explain its
  consequences.
- Assets SHOULD recommend resolving architectural divergence through an ADR and SHOULD offer
  to help the user document an ADR requirement in the repository's constitution or agent
  instructions. They MUST obtain user acceptance before adding that requirement and MUST
  honor a user's decision to opt out of the ADR workflow.
- An ADR workflow is mandatory for an action only when the consuming repository's accepted
  principles require it or the user explicitly opts into it. Otherwise, agents MUST ask the
  user how to proceed and MUST NOT assume approval to change architectural intent.
- When an ADR workflow applies, the proposal MUST identify the forcing requirement,
  conflicting constraint, feasible options and tradeoffs, and affected repository artifacts.
  Changes MUST wait for the decision required by that repository's ADR process.

Rationale: ADRs can resolve architectural divergence, but package assets cannot impose that
governance on a consuming repository.

### VI. Documented Feedforward, Opt-In Feedback

- Package assets MAY help users maintain architecture documentation or capture existing
  structure when the repository's principles or the user's request authorize that work.
- Fitness functions and other functional tests are the only code-writing exception to the
  documentation-only boundary in Principle VII. Their creation MUST be authorized by an
  explicit user request or an existing, accepted development principle. Without either,
  agents MUST ask permission and MUST NOT generate them.
- When authorized, fitness functions MUST act as computational feedback signals for
  alignment with the repository's accepted intent, including its SDD specifications and
  adopted architecture artifacts such as ADL, C4/LikeC4, or PlantUML.
- Assets MUST report detected divergence and MUST NOT silently resolve it by changing code
  or architecture documentation.

Rationale: Automated feedback can protect architecture, but creating it is a repository
decision.

### VII. Consuming-Repository Principles and Bounded Writes

- Agents, skills, tools, instructions, prompts, and hooks MUST treat the consuming
  repository's accepted development principles, SDD Markdown specifications, and architecture
  documentation as authoritative. Package guidance MUST complement those sources and MUST NOT
  override them or introduce new principles as if they were already accepted.
- If authoritative sources conflict or do not settle a decision, agents MUST identify the
  conflict or gap and ask the user. They MUST NOT choose an architectural standard by
  inference.
- A pattern inferred from code structure, including Clean/Onion Architecture, CQRS, or an
  Adapter pattern, MUST NOT be treated as a repository requirement without user
  confirmation. Agents MAY explain the evidence and suggest documenting the pattern as a
  development principle.
- When acting in a consuming repository, package assets MUST limit ordinary file changes to
  documentation under its architecture/ folder. They MUST NOT modify application or other
  source code. The only code-writing exception is authorized fitness functions or other
  functional tests as defined in Principle VI.

Rationale: Package assets assist with the repository's decisions while keeping both authority
and write scope explicit.

## What Every Package Asset Must Carry

| Asset | Must carry |
| --- | --- |
| Agent | Names accepted repository principles it follows; checks tools; cites evidence; reports conflicts; observes the repository's write boundary and opt-in requirements. |
| Skill | Computes facts deterministically where possible; stays language-agnostic unless it is an adapter; respects repository authority and write scope; checks required tools. |
| Instruction | Applies to the right paths; points agents to repository-authored principles and documentation without copying or overriding them. |
| Prompt | Is an entry point into a governed workflow; preserves user confirmation and opt-in requirements. |
| Hook | Enforces only repository-approved rules; runs fitness functions only when their creation and execution are authorized. |

Each package README MUST state which principles its assets implement and list its known
divergences.

## Artifact Model and Change Flow

```text
accepted repository principles / SDD specifications / existing code
        |
        v
architecture documentation       (only formats adopted by the repository)
        |
        v
authorized fitness functions     (optional computational feedback)

divergence -> report and recommend ADR -> user decision
           -> authorized documentation -> optional tests
```

- ADL, C4/LikeC4, and PlantUML are used only when adopted by the consuming repository.
- Fitness functions are optional and require authorization under Principle VI.
- ADRs are recommended for architectural divergence. They are required only when the
  consuming repository's accepted principles or the user's explicit choice says so.

## Delivery Constraints

These rules constrain the form in which assets are delivered. They are not behavior that the
assets instill in consuming agents.

- Every shipped agent, instruction, prompt, skill, and hook MUST belong to an APM-compliant
  package under packages/<package-name>/, with its own apm.yml manifest and .apm/ asset tree.
- A package MUST be cohesive: one purpose, a clear name, and a README listing its assets.
- Dependencies between packages, and on external APM skills or MCP servers, MUST be declared
  in apm.yml, never assumed from the consuming repository.
- Each package MUST be versioned independently with semantic versioning.
- Development tooling is exempt and MUST NOT be placed in packages. This covers Spec Kit
  agents, prompts, scripts, and templates under .github/ and .specify/, including those used
  to build this collection's agents, and other tooling installed only to develop this
  repository.

## Governance

- This constitution governs the behavior and content of package assets. It does not
  prescribe how maintainers author them or impose its architectural process on consuming
  repositories.
- Package assets MUST respect the consuming repository's accepted principles and MUST pause
  for user direction when its sources conflict or leave a decision open.
- Amendments are made through /speckit-constitution in a reviewed change. Each amendment
  MUST state its rationale and its effect on existing packages and specs.
- Versioning follows semantic versioning: MAJOR for backward-incompatible governance or
  principle removals or redefinitions; MINOR for new principles or sections or materially
  expanded guidance; PATCH for clarifications and other non-semantic refinements.
- Every spec and plan for a package asset MUST check the asset's intended behavior against
  these principles and the authority and write boundaries of its consuming repositories.
  Non-compliance MUST be fixed or recorded as a known divergence in the package README.

**Version**: 3.0.0 | **Ratified**: 2026-12-10 | **Last Amended**: 2026-12-12
