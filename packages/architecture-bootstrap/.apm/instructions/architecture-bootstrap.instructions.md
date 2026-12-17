---
applyTo: "**/architecture/**"
---

# Architecture Documentation Boundaries

Use the consuming repository's accepted principles, specifications, architecture
documentation, and ADRs as authoritative. Cite a path and locator or an available tool
result for each architecture claim. Do not infer a requirement from code structure.

Do not introduce a modeling vocabulary, architecture style, governance registry, or
fitness function unless the repository has adopted it or the user explicitly authorizes
it. Do not invent gate IDs or enforcement claims. Preserve existing files and decisions.

Report conflicts and their consequences. Recommend an ADR when appropriate, but require
one only when the repository's accepted process or the user requires it. Obtain the
applicable decision before changing established intent.

Ordinary package writes in a consuming repository are limited to documentation under the
confirmed workspace's `architecture/` directory. Do not modify application source.
Check required tools and MCPs before using them; report unavailable, invalid, stale, or
incomplete evidence rather than filling gaps by inference.
