---
name: architecture-tooling
description: Detect workspace stacks and prepare explicitly authorized architecture CLIs and MCP connections, reporting each independently.
---

# Architecture Tool Readiness

## Detect and decide

Inspect only the confirmed workspace. Skip generated output, dependencies, installed
agent-package resources, and links
escaping it; report inaccessible areas as unexamined rather than empty. Use
`references/stack-markers.yml` to identify candidate stacks and cite the matching paths.
Do not treat a project marker alone as evidence that source code exists.

Distinguish no code, ambiguous code, supported code, and unsupported code; report every
stack separately in a mixed workspace. For a supported candidate, delegate confirmation,
tool preparation, and extraction to its adapter. If source exists without a recognizable
marker, report the stack as ambiguous rather than empty. Do not select or install an
adapter based solely on a guess.

For each missing tool, explain its source, proposed version, installation location, scope,
prerequisites, and possible filesystem effects. Ask the user to select a scope before
installing; no choice or a denied permission leaves the step pending. Respect both host
permission decisions and repository principles. Never retry a denied action by changing
the route. A user selection does not authorize ordinary writes outside `architecture/`.
Offer manual setup instructions if configuration would require such writes.

Reuse compatible installed tools; do not silently reinstall or download tools. Do not use
auto-downloading launchers to avoid an installation prompt. Separate independent actions:
an unavailable component stops only actions that depend on it.

## LikeC4

Check the installed `likec4` CLI and its version; an authorized installation must use a
reviewed, pinned version. The official npm package provides both the CLI and the local MCP server. Candidate
`likec4@1.61.1` declares Node.js `>=22.23.3` and depends on `@hpcc-js/wasm-graphviz`,
whose registry description identifies a WebAssembly build of Graphviz. Current Graphviz
uses EPL-2.0; the exact bundled Graphviz version and license have not been verified.
EPL-2.0 is a weak-copyleft license with distribution obligations, not an automatic
prohibition on commercial use. Explain known and unresolved dependency licenses, and
respect the consumer's license policy. The locked `lightningcss` dependency and its
platform packages declare MPL-2.0; review their file-level obligations and notices before
redistribution or modification. Check the installed version's help before constructing
commands.

After the user chooses a scope and approves its effects, copy the two files from the
installed skill's `references/likec4-runtime/` to a new, dedicated approved directory
outside the consumer repository, then run
`npm ci --prefix <approved-directory> --cache <approved-cache-directory>`.
This installs `likec4@1.61.1` and its locked dependencies; npm can download packages and
execute lifecycle scripts. `npm ci` removes any existing `node_modules` in that directory,
so do not use a directory containing user data or another installation. The executable is
under the directory's `node_modules/.bin/` (`likec4.cmd` on Windows). Verify its version
and configure the host to use that selected executable rather than an unrelated PATH entry.
Adding it to PATH is a separate user-controlled action.

The official stdio command is `likec4 mcp --stdio`. Give the host the selected workspace
as its working directory or supported workspace setting. The user must approve server
registration and start the server using their host. Never treat a registered or running
process as a live connection until the host reports a successful MCP initialization.

## PlantUML

Check the separately installed PlantUML CLI and MCP independently. The official
`@plantuml/mcp-js@0.2.4` declares MIT, but its dependency range can resolve to
`@viz-js/viz@3.32.0`, whose build includes Graphviz. Current Graphviz uses EPL-2.0.
Explain its weak-copyleft distribution requirements and unresolved exact dependency
licenses, and respect the consumer's license policy. The MCP runs on Node.js and does
not require Java. Its locked dependency set was tested with Node.js 22.23.3 and
26.15.0; do not assume an older Node release is compatible.

After a separate scope decision and approval, copy the two files from the installed
skill's `references/plantuml-mcp-runtime/` to a new, dedicated approved directory
outside the consumer repository, then run
`npm ci --prefix <approved-directory> --cache <approved-cache-directory>`.
This installs `@plantuml/mcp-js@0.2.4` and its locked dependencies; npm may download
packages and execute lifecycle scripts, and removes any existing `node_modules` in that
directory. Register the resulting `node_modules/.bin/plantuml-mcp-js` executable
(`plantuml-mcp-js.cmd` on Windows) through the host; do not rely on an auto-downloading
launcher. Check the executable and ask the user to start it.

For the CLI, candidate `plantuml-mit-1.2026.10.jar` is listed in the official
[v1.2026.10 release](https://github.com/plantuml/plantuml/releases/tag/v1.2026.10) with
SHA-256 `30a66b81a16127fd3ec560992f31964fe9ae3f1233c614ef4558a4558a21489e`. This is
release metadata, not a locally verified download. Review the JAR's bundled components
and obtain approval for a selected installation scope before downloading it. Place it in
the approved location and verify its digest before use. A compatible Java runtime is
required; check `java -version` and `java -jar <approved-mit-jar> -version`. The JAR's
MIT license does not determine the runtime's license. OpenJDK uses GPLv2 with the
Classpath Exception, not MIT or Apache-2.0. Do not automatically install a Java runtime
under a permissive-license assumption: verify the chosen runtime's license or leave the
CLI pending for an explicitly authorized exception. For example, the Windows x64
[Eclipse Temurin 21.0.13.1+2 JRE archive](https://github.com/adoptium/temurin21-binaries/releases/tag/jdk-21.0.13.1%2B2)
uses GPLv2 with the Classpath Exception and was tested separately with the MIT JAR. Its
archive SHA-256 is `e15ee1e54a5a3b38027a09cedfa87bc3348d7dd3ce50866dd3d9671d7fffc6c1`.
After an approved scope and license decision, download the matching archive from the
release, verify the digest, and extract it to that location. Use its `bin/java` executable
to run the verified JAR; do not assume the runtime is on the user's PATH. Other operating
systems need their own matching archives and checksums.
Review exact versions, transitive licenses and hashes, explain their effects, and obtain
approval. Do not silently build or download. Do not select the
default GPL JAR or a different server merely because it shares the PlantUML name.

The upstream Java MCP's source is MIT, but its documented build references the default
PlantUML engine; do not assume the whole assembled server is MIT. Bootstrap verifies
presence and live connection, not rendering or diagram-validation behavior. The JS MCP
documents additional features, but their availability remains unverified until tested.

## Report and follow up

For every CLI and MCP report installed, configured, and connected states separately,
alongside the selected version and scope where known. Use `ready`,
`pending_user_action`, `unsupported`, or `failed`, with an explanation and next step for
each non-ready item. A server requiring a host start or restart remains pending until
the host confirms a live connection. A missing prerequisite or an executable absent from
PATH does not prove that a tool is not installed elsewhere; report the observed condition
and leave installation unverified unless its absence has actually been established.
Include the overall state for each individual tool and MCP, not only its installation,
configuration, and connection observations. Do not fabricate an MCP result.

Prompt the user to start or enable applicable MCPs. For VS Code, point to its official
[MCP management guide](https://code.visualstudio.com/docs/agent-customization/mcp-servers)
and [extension installation guide](https://code.visualstudio.com/docs/configure/extensions/extension-marketplace).
The [LikeC4 extension](https://marketplace.visualstudio.com/items?itemName=likec4.likec4-vscode)
is an option, not a substitute for MCP readiness. For other known IDEs, use their official
instructions; if the IDE is unknown, give general guidance and ask the user to consult
their host documentation. The user installs extensions; this skill must not install them.
Before suggesting an extension or rendering service, disclose that previews may transmit
diagram content and advise reviewing its publisher, licensing, configuration, and privacy.
