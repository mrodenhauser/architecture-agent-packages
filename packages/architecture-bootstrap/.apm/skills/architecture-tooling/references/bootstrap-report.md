# Bootstrap Report

Start with the confirmed workspace root and the sources used to select it. Show proposed
actions and their effects before requesting decisions.

For each scaffold entry report its relative path, action, outcome (`created`, `reused`,
`pending`, `conflict`, or `failed`), and any decision or remediation needed.

For each detected stack report evidence paths, confidence, applicable adapter, and
unsupported or unexamined portions.

For each tool and MCP report its purpose, version and selected scope when known, separate
installation, configuration and live-connection observations, and overall `ready`,
`pending_user_action`, `unsupported`, or `failed` state. Explain every non-ready state
and identify its affected dependent action. Include requested components whose checks
could not run, identifying their state as unverified rather than omitting them. Report
adapter extraction capability separately from MCP connectivity. Use the registered MCP
names `architecture-likec4`, `architecture-plantuml`, and `architecture-dotnet-evidence`
so each entry identifies the exact component.

End with the user's pending decisions and manual actions, including starting MCPs and
installing relevant IDE extensions. Never label an unverified connection as ready.
