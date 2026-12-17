---
name: dotnet-architecture-evidence
description: Prepare the .NET Roslyn evidence adapter and report safe extraction readiness for a confirmed workspace.
---

# .NET Architecture Evidence

Confirm detected .NET code using workspace-relative project and source paths. An empty
project marker alone does not establish that code exists. Report ambiguous and unsupported
portions separately; do not claim support for F# or Visual Basic unless the installed
adapter actually supports those languages.

Check for the required SDK and the package's Roslyn MCP. Explain the source, version,
installation scope and effects of each missing prerequisite and ask the user to select
its scope. Respect host and repository policy, and leave the capability pending when
installation, configuration, or live MCP connectivity cannot be verified. Prompt the
user to start the server; do not claim that a process is connected merely because it
is installed.

Locate `server/ArchitectureEvidenceMcp.csproj` relative to the installed copy of this
skill, not the package author's checkout. The server requires .NET 10; compiling it may
restore packages and write build outputs, so explain those effects and obtain approval
for their location before doing so. If the installed skill location is read-only or
build outputs would violate the consumer's write boundary, leave setup pending and
provide an approved external build location rather than writing into the repository.
The host can start the built server with `--workspace` and the confirmed absolute root.
The APM declaration instead uses `--workspace-from-environment`, which requires the
host process to receive `ARCHITECTURE_EVIDENCE_WORKSPACE` set to that absolute root.
It registers the executable name `ArchitectureEvidenceMcp` but does not build, install,
or approve it. Before starting it, have the user configure the verified published executable
and environment in their host; do not rely on an unrelated executable found on PATH.
Check MCP initialization and tool discovery through the host, then call
`describe_workspace` and compare the reported root with the user's confirmed root before
reporting the MCP connected or extracting evidence. If the root differs, stop and request
the user to correct the host configuration. Keep configuration outside `architecture/`
as a user-performed action unless the consuming repository explicitly permits it.

For an approved external artifacts directory, one .NET 10 SDK publish command is:

```powershell
dotnet publish "<installed-skill>\server\ArchitectureEvidenceMcp.csproj" --configuration Release --artifacts-path "<approved-external-directory>" -p:RestoreLockedMode=true -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -p:ManagePackageVersionsCentrally=false
```

The published executable is under `publish/ArchitectureEvidenceMcp/release/` inside
that directory. This prevents the usual build outputs from being written into the
installed skill and disables automatic `Directory.Build` imports; it is not a sandbox
for untrusted SDKs, NuGet configuration, or project evaluation. Review restore sources,
cache and other SDK effects before approval. Report a missing or incompatible SDK, failed
restore or build, and unsupported target frameworks with diagnostics and remediation;
do not infer that a failed project load analyzed its code.

Extraction is a separate, explicit user request. Project loading may execute build logic.
For project-aware extraction explain that the current implementation requires Windows
with a trusted local Docker Desktop Linux daemon and a pre-existing, approved Linux amd64
SDK image with local image ID
`sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71`.
It does not pull or install Docker or the image. Ask the user to confirm the Docker daemon
is local and trusted, and obtain separate explicit approvals for extraction and project
evaluation. Explain that the entire workspace is mounted read-only into the container,
even paths excluded from the evidence snapshot; project logic can read those files.
Docker isolation depends on the daemon and host being trusted and is not a guarantee
against malicious code escaping the container. Never use a remote daemon or send workspace
source to a remote service. If the requirements or permissions cannot be verified, stop
project evaluation and report it as unavailable.

The MCP exposes `extract_project_evidence` and `publish_project_evidence` for an
isolated project evaluation. It uses no container network, a read-only root and workspace,
an unprivileged user, resource limits, a 60-second timeout, bounded output, and a
best-effort cleanup that reports failure. Recursive read-only bind mounts are required.
It evaluates one project using the pinned SDK and default configuration; at most 100
C# files totaling 10 MiB are analyzed in pages of 25. References are reported unresolved,
and isolated Roslyn semantic bindings do not represent verified build bindings. Generated
sources, external dependencies, other configurations and target frameworks may be omitted.
Results are always partial; dependency freshness is unverifiable. The exact local image
ID is a pin, not proof of its publisher or license. Have the user obtain and review the
image using an approved process, then verify the local ID; do not pull it yourself.

The server also exposes `extract_csharp_syntax` for selected source pages,
`extract_partial_evidence` for a neutral bundle, and `publish_partial_evidence` for a
generated bundle. Each requires workspace trust and explicit extraction approval;
publication also requires a separate explicit approval. Its isolated compilation does not
evaluate projects or resolve external dependencies; semantic references are conditional,
not verified build bindings, and evidence must always remain partial. These syntax-only
tools report literal, unconditional project and package
references in project XML as unresolved declarations; conditional or nonliteral
references are omitted with a diagnostic. Its publication result reports freshness as unverifiable
when dependency state cannot be checked. Do not infer missing facts or treat the partial
workflow as complete project analysis.
Report MCP connectivity separately from extraction capability: a successful handshake and
matching root do not establish that Docker, the image, consent, or isolation are ready.

After confirming a live connection and the required approvals, select one C# project and
call `extract_project_evidence` with the confirmed included and excluded roots. Inspect its
completeness and omissions before passing the neutral bundle to common orchestration.
Call `publish_project_evidence` only when the user has separately approved writing
generated evidence, the scaffold's `architecture/` directory exists, and the exclusions cover
`architecture/generated/evidence/`. If the host cannot connect or a tool call fails, stop
that extraction and report the failure; do not fabricate a bundle or use a different tool
without a new decision.
