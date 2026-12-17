# Architecture & Diagrams Guidance
The tree below is an example, not a required repository layout. Follow the consuming repository's
accepted principles, specifications and architecture documentation, and ask the user when they conflict
or leave a decision open. Ordinary agent writes are limited to documentation under `architecture/`;
paths outside it illustrate possible existing files, not permission to create or modify them.

The repository's accepted principles or the user must authorize adoption of the package vocabulary and
other proposed artifacts before they are introduced. Existing repository vocabulary must not be
overwritten, replaced or silently forked. If it differs or lives elsewhere, stop and ask how to proceed;
scope confirmation alone is not authorization.

Report architectural conflicts and their consequences. Recommend an ADR and offer to help document an
ADR requirement, but ask for acceptance before adding one and honor a user's decision to opt out. Follow
the repository's accepted ADR process when it requires one or the user opts in; otherwise ask how to
proceed without assuming approval. An applicable ADR proposal identifies the forcing requirement,
conflicting constraint, feasible options and tradeoffs, and affected artifacts; wait for the process decision.
Before a planning or coding agent changes established architecture or fitness functions to optimize or
make feasible a feature implementation, prepare an ADR and obtain the approval required by the repository's
process. Do not make those changes while the ADR is pending or rejected. A human may confirm a principle
directly without an ADR.

```text
/
├── .github/
│   ├── copilot-instructions.md       # Global routing & phase-gating policies
│   └── skills/                       # Agent skills (LikeC4/PlantUML, Earned Guide Synthesizer)
├── .specify/
│   └── memory/constitution.md        # Repository principles, when present
│
├── specs/                            # 1. INTENT + FEATURE-SCOPED DELTAS (Spec Kit native)
│   └── 001-feature-name/
│       ├── spec.md                   # Product intent & acceptance criteria
│       ├── plan.md                   # Feature technical plan (updates /architecture)
│       ├── research.md               # Feature-level trade-offs & exceptions
│       ├── tasks.md                  # Execution DAG
│       └── diagrams/                 # Scoped C4 Level 4 PlantUML (*.puml) for this feature
│
├── architecture/                           # Framework-agnostic, 🔒 Branch Policy protected
│   ├── arch-as-code.json                   # Confirmed analysis scope: build groupings, units, deployables, systems, accepted gaps
│   ├── likec4.config.json                  # Project root: scans model/ & flows/ for all .c4 files
│   │
│   ├── model/                              # STATIC STRUCTURE (All 4 C4 Levels)
│   │   ├── specification.c4                # Vocabulary, when adopted by the repository
│   │   ├── c1-context.c4                   # C1: Actors & external systems (LikeC4)
│   │   ├── c2-containers.c4                # C2: Deployable containers & bounded contexts (LikeC4)
│   │   ├── c3-components/                  # C3: Components + assembly/namespace metadata (LikeC4)
│   │   │   ├── orders-api.c4
│   │   │   └── orders-worker.c4
│   │   └── l4/                             # C4 Level 4: Class & pattern blueprints (PlantUML)
│   │       ├── captcha-solver-adapter.puml # Grouped flat or by bounded context/module
│   │       └── order-pricing-strategy.puml
│   │
│   ├── flows/                              # RUNTIME BEHAVIOR & TRANSACTIONS
│   │   ├── order-submit.c4                 # C1–C3: Cross-component sequence (LikeC4 dynamic view)
│   │   ├── dlq-bulk-replay.c4              # C1–C3: Cross-container async saga (LikeC4 dynamic view)
│   │   └── l4/                             # C4 Level 4: Code-level sequences (PlantUML)
│   │       ├── order-submit-pipeline.puml  # Free to span multiple modules/patterns
│   │       └── captcha-fallback-chain.puml
│   │
│   ├── generated/                          # COMPILED ARTIFACTS (tool-written, never hand-edited; manifest.json detects edits)
│   │   ├── evidence/                       # Per-unit code evidence (units/<unit-id>.json) merged into index.json
│   │   ├── runtime/runtime-evidence.json   # Runtime facts joined to modeled elements
│   │   ├── drift/findings.json             # Drift findings against the baseline
│   │   ├── manifest.json                   # SHA-256 of every generated file
│   │   └── likec4.json                     # Compiled static + dynamic graph consumed by architecture tests
│   │
│   ├── baseline/                           # ACCEPTED BASELINE (human-approved)
│   │   ├── baseline.json                   # Accepted structural facts and their approval
│   │   └── projection.json                 # Structural projection of the model used for drift comparison
│   │
│   ├── adrs/                               # Architecture Decision Records (ADR-0001-*.md)
│   ├── guides/                             # Authoritative pattern guides (SSoT for Earned Pointers)
│   ├── governance/
│   |   ├── traceability.yml                # Fitness gate IDs (FF-*), scenario IDs, & CI status
│   |   └── nfr-baselines.yml               # Latency, retry, idempotency, & security targets
│   └── patterns/                           # Durable C4 Level 4 PlantUML (*.puml) for core platform patterns
│           └── core-pattern-example.puml   # Not tied to a single feature/capability or spec
│
├── src/                              # 3. IMPLEMENTATION (+ Compiled Contracts)
│   ├── MyProduct.Contracts/          # 🔒 Locked DTOs, interfaces, events, FSMs
│   └── MyProduct.*/                  # 🔓 Agent-implemented runtime projects
│
├── tests/
│   ├── MyProduct.Architecture.Tests/ # 🔒 ArchUnitNET suite driven by /architecture/model/likec4.json
│   ├── MyProduct.NFR.Tests/          # 🔒 Performance & NFR assertions
│   └── MyProduct.UnitTests/          # 🔓 Functional tests
│
└── docs/                             # 4. HUMAN DOCS & DERIVED PRESENTATIONS (Non-authoritative)
    ├── diagrams/                     # Non-authortative, pretty (stakeholder readable) diagrams, derived from authoritative diagrams
    └── presentations/                # Derived Mermaid / Archify HTML explainers for leadership[cite: 2, 3]
```