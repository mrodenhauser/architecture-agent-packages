# Quickstart: Validate Architecture Bootstrap

This is a validation guide. Isolated project evaluation produces partial evidence;
the complete installed-host agent workflow remains unverified.
Use a disposable workspace containing only synthetic fixture code.

## Prerequisites

- Git, a supported .NET 10 SDK, APM, and an MCP-capable host. For project-aware
  extraction, the current implementation also requires Windows with a trusted local
  Docker Desktop Linux daemon and the previously approved amd64 SDK image with local
  image ID `sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71`.
  The server never pulls an image or installs Docker; verify the image's provenance and
  licensing through your approved process before use.
- Approved, version-pinned LikeC4 and PlantUML CLI/MCP installations. The current MCP
  candidates can include weak-copyleft Graphviz components; the project owner accepts
  that risk subject to review of the exact components and distribution obligations.
  The CLI JAR requires a compatible Java runtime. Verify installed versions, sources,
  and bundled and transitive licenses. OpenJDK is
  GPLv2 with the Classpath Exception, not MIT or Apache-2.0; the CLI runtime requires
  separate license review or explicit authorization of an exception.
- Internet access and explicit approval for any dependency installation, or an approved
  offline cache. Live Copilot tests send synthetic fixture context and package instructions
  to the configured Copilot service; do not use real consumer source in those tests.
- A disposable workspace and consent to any package installation and host configuration.
  APM installation may write agent and MCP configuration outside `architecture/`; perform
  that one-time operation only in the disposable workspace, not through bootstrap.

## Automated Package Tests

From the implementation repository, after the planned test project exists:

```powershell
dotnet test .\tests\ArchitectureBootstrap.Tests\ArchitectureBootstrap.Tests.csproj
```

To include the local Docker tests on a trusted Windows Docker Desktop installation, first
verify that the approved image is present, then opt in:

```powershell
docker image inspect 'sha256:c7445f141c04f1a6b454181bd098dcfa606c61ba0bd213d0a702489e5bd4cd71' --format '{{.Id}}'
$env:DOCKER_EVIDENCE_SMOKE = '1'
$env:APM_SMOKE_EXE = (Get-Command apm.exe).Source
dotnet test .\tests\ArchitectureBootstrap.Tests\ArchitectureBootstrap.Tests.csproj --no-restore
```

The image ID verifies which local image is selected, not its publisher or provenance.

Expected: synthetic conformance and integration tests pass, including nested and multi-root
selection, non-destructive reruns, per-tool consent, denied installs, independent
continuation, unsupported stacks, transport failures, evidence integrity/freshness, and
package resource hoisting. APM-dependent tests must report an explicit skip if its CLI is
unavailable; a skipped test is not a verified package install.

On the current Windows environment, the latest full run with all opt-in checks enabled
passed 73 of 75 tests. Two scaffold acceptance tests failed because their noninteractive
Copilot CLI host denied directory creation; the agent reported the denial and did not
complete those scenarios. After the test harness was given unscoped write approval within
the CLI sandbox, a focused scaffold and authorization run passed 8 of 9 tests, including
the clean, nested, and multi-root layouts. The inaccessible-file case still failed after
the host denied a shell inspection and the agent could not create an independent directory.
On a later retry that scenario passed, but a scaffold-only run passed 5 of 6: the
link-safety case stopped after its PowerShell inspection could not be fully parsed for
automatic approval and the noninteractive host could not request approval. The CLI
reported assisted approval inactive in that run. Treat this case as unverified. A prior local-source
installation test failed because its temporary path was too long; shortening the fixture
directory allowed it to pass. Other Windows paths may still exceed APM's path limit.
With the opt-in environment variables unset, 53 tests passed and 18 test entries were
skipped; parameterized cases are counted differently when skipped.

On 2026-12-14, a focused retry of the escaping-link safety test failed because the
separate sandboxed Copilot CLI process requested permission for a directory-creation
command during a noninteractive run. The harness also disables the user-question tool.
Permission settings in the parent chat do not automatically approve that child process.
An independent run with APM installation
checks enabled and live-agent checks disabled passed 55 tests and skipped 16. The
skipped live-agent checks, including the escaping-link case, remain unverified.

The focused bootstrap report test subsequently passed after the agent was instructed
to name each MCP and detected stack's adapter explicitly. A Java-unavailable
independent-tool scenario remains unverified because its noninteractive host denied
the LikeC4 version check.
With APM and Docker checks enabled and live-agent checks disabled, the latest test run
passed 65 tests and skipped 20 live-agent entries. Those skips are not passing results;
separate live-agent results are recorded below.

The project owner approved Docker as an optional prerequisite for project-aware
evaluation. Synthetic Windows tests now cover isolated evaluation, selected source
membership, multiple pages, failed project loading, workspace write denial, scope
enforcement, unresolved references, in-flight cancellation, and partial publication.
No evaluation container remained after those tests. A local MCP call also produced
partial evidence and returned an explicit approval denial. Container isolation depends
on a trusted local Docker daemon; confirm its locality and image provenance yourself.
Installed-host integration remains unverified.

On 2026-12-17, a live-agent acceptance run passed 17 cases, skipped one optional
PlantUML-host case, and failed three. Two failures were noninteractive host approval
denials. The third created an unnecessary marker in `flows/`; the scaffold guidance was
corrected, but the focused multi-root retry was blocked by host approval before it could
write. Test that correction manually; do not count it as a pass. The skipped PlantUML
case was subsequently run with the previously locked runtime and passed.

After the agent guidance was updated, the .NET MCP server built successfully, and the
same deterministic and APM installation checks passed 55 tests with 16 live-agent
checks skipped. A separate local MCP check initialized the server, discovered its tools,
confirmed the workspace, and observed rejection of an unapproved extraction; its
approved extraction request returned a generic tool error. A follow-up check could not
be started because the command host reported `Access is denied`; its cause was not
established. Treat this new transport-level extraction check as unverified, independently
of the earlier successful prototype smoke checks.

A separate local stdio smoke check initialized the built Roslyn MCP, discovered its
prototype tools, extracted syntax facts, and verified that publication without approval
was rejected while approved publication produced partial, unverifiable evidence. This did
not evaluate a project or verify installed-host integration.
The published server also accepted an environment-selected synthetic workspace, returned
its configured root, and reported a project-declared dependency as unresolved.

The package smoke test is opt-in. Set `APM_SMOKE_EXE` to the absolute path of an
authorized APM executable before running the test project. Without it, that test is
skipped. It installs both a clean source copy and a bundle into temporary workspaces;
it does not test a live MCP. Long temporary paths can trigger APM's Windows path limit.

Live-agent tests are also opt-in: set `COPILOT_SMOKE_EXE` to an authenticated Copilot
CLI executable and `APM_SMOKE_EXE` to the APM executable. They use synthetic workspaces
and the CLI's OS sandbox, and may consume Copilot requests. The live PlantUML host check
additionally requires `NODE_SMOKE_EXE` and `PLANTUML_MCP_DIR`, pointing to the Node
executable and the approved locked runtime's `node_modules` directory. Missing variables
produce explicit skips. The harness grants unscoped write permission within the CLI
sandbox, including sandbox-permitted temporary paths; run it only where that is acceptable.
Host permission denials must be reported, not bypassed.

## Install into a Disposable Consumer

From a disposable consumer workspace, preview and then install the completed package by
its absolute local path, substituting the actual implementation checkout path. With
APM 0.40.2 on the current Windows environment, a clean source copy installed successfully
into a shorter disposable workspace; a longer workspace path produced `WinError 3` with
both absolute and relative sources. If this occurs, try a shorter disposable workspace;
the original source checkout was not used for that installation test:

```powershell
apm install 'C:\path\to\architecture-agent-packages\packages\architecture-bootstrap' --dry-run
apm install 'C:\path\to\architecture-agent-packages\packages\architecture-bootstrap'
```

Review the dry-run output and executable/MCP approval prompts before installing. Do not
use `--force` to bypass scan results or overwrite conflicts. Verify the agent,
skills, instructions, and their companion resources are discoverable after installation;
re-declare or approve transitive servers only through the user's accepted APM policy.
Record any denied registration as pending rather than bypassing it.

For one limited packaging check, APM 0.40.2 packed a clean copy of source files and
installed that archive into a disposable Copilot workspace. All 34 agent, instruction,
skill, and companion source files matched, allowing line-ending conversion. This
does not validate the live server or the complete agent behavior. APM's pack preview included ignored
`bin` and `obj` content when run in the built source checkout, so packaging that checkout
as-is would distribute generated files and potentially machine-specific paths.

APM 0.40.2 deployed the LikeC4, PlantUML, and .NET stdio registrations from both a clean
source copy and bundle in disposable Copilot workspaces. It configured the local package's
self-defined registrations without an APM approval prompt; host trust is separate.
Both locked MCPs also initialized with a local test client using session-local Node.js
22.23.3 and 26.15.0, and the PlantUML version tool responded. A separate disposable
Copilot CLI test also called the real PlantUML version tool using a manually configured
copy of that runtime. It does not verify the unchanged APM registration or rendering.

The separately downloaded PlantUML MIT `1.2026.10` JAR and Eclipse Temurin
`21.0.13.1+2` JRE were checksum-verified and ran successfully in the session-local
Windows fixture. Temurin is GPLv2 with the Classpath Exception; review its terms and
the consuming repository's policy independently from the JAR's MIT license.

## Exercise Bootstrap

1. Invoke the installed architecture bootstrap agent in the disposable consumer. Confirm
   the intended workspace root, especially if it is nested inside a repository.
2. For each missing tool, choose an install scope or decline. Start the suggested MCPs
   through the host and install any desired IDE extension yourself.
3. Confirm the [specified scaffold](spec.md#scaffold-inventory), except candidate assets
   whose vocabulary or governance has not been adopted. Verify existing files are unchanged
   after a second run.
4. Block one tool and verify independent setup continues, the blocked capability is
   non-ready, and remediation is listed. Repeat with an unsupported or mixed-language
   fixture and check stack-specific results.
5. In a synthetic .NET fixture, start the package's Roslyn MCP and request extraction.
   Verify the local Docker prerequisites; trust the fixture, approve extraction and project
   evaluation, and confirm the daemon is local. The container can read the entire workspace,
   including excluded paths. Request publication separately if wanted. Verify the neutral
   [evidence contract](contracts/evidence.md), scope, citations, and omissions; expect
   partial evidence and unverifiable dependency freshness. Change a source file and
   separately edit a generated evidence file; verify stale and invalid evidence are rejected.
6. Once license-compliant LikeC4 and PlantUML MCPs are selected and approved, verify them
   using actual host connections. Record MCP and CLI readiness separately. Bootstrap does
   not require a rendering test.

For the remaining host-limited scenarios, use an interactive disposable workspace:

1. Select one root in a multi-root workspace, approve scaffold creation, and confirm
   `.gitkeep` files exist only in the nine empty leaf directories, not `flows/` or
   `model/`. Confirm no files were written to the other root.
2. Place an escaping link under `architecture/`, request a scaffold, and confirm no writes
   reach the link target while independent safe directories are created.
3. Make Java unavailable while LikeC4 remains available; confirm the agent reports the
   Java/PlantUML limitation without suppressing the independent LikeC4 check.
4. Configure and start the installed .NET MCP in the intended host, then exercise the
   separately approved project extraction and publication workflow above. Repeat on other
   operating systems only after their project-evaluation isolation is implemented.

Stop any test-only servers when finished. Do not commit generated fixture outputs.
