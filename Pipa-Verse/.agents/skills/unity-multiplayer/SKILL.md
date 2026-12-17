---
name: unity-multiplayer
description: Design or modify Unity multiplayer behavior involving ownership, replication, synchronization, sessions, or network reliability. Use only after identifying the networking stack actually used by the project.
---

# Unity multiplayer workflow

1. Inspect package manifest, code, scenes, and session setup to identify the real networking provider. Do not assume multiplayer is implemented because it is a product goal.
2. Trace authority/ownership, serialization, spawn/despawn, reconnect, latency, and failure paths relevant to the request.
3. State the minimum contract and compatible change. Preserve the current provider/protocol unless migration is explicitly requested.
4. Add focused tests for deterministic logic; use a supported multi-client/runtime harness for network behavior when available. Label simulations and unit tests accurately.

Tools: repository inspection and installed networking test facilities. No server/MCP is presumed.

Done when the actual stack and validation limits are explicit.
