---
name: task-orchestration
description: Choose direct execution, one specialist, or coordinated parallel subagents for a complex engineering request. Use only when task complexity, independent workstreams, or review risk make explicit orchestration useful.
---

# Task orchestration

- Direct: questions, small localized changes, and clear low-risk tasks.
- Specialized: a bounded Unity, Blender, performance, debugging, or security task requiring focused expertise.
- Coordinated: architectural or multi-subsystem work, broad investigations, or high-risk integration with independent workstreams.

Before delegating, identify independent read-only investigations or non-overlapping outputs. Give each subagent a narrow question, expected evidence, and a read-only constraint when possible. Avoid delegating serial work, duplicate review, or simultaneous edits to the same files. Limit parallelism to the smallest useful group and consolidate conflicts in the main thread.

Delegation uses Codex native subagents; no custom scheduler or Claude hook protocol is assumed. If subagents are unavailable in the current client, continue serially and report the limitation.

Done when the strategy is proportionate, outputs are reconciled, and the original request is verified.
