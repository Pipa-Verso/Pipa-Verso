---
name: blender-assets
description: Inspect or automate Blender models, rigs, animation, materials, Geometry Nodes, or Unity asset export. Use when a task requires Blender or a .blend asset; establish the target file and whether Blender/MCP is actually available before editing.
---

# Blender asset workflow

1. Identify the exact `.blend` source and intended output. Inspect adjacent naming/export conventions and preserve approved source assets.
2. Prefer read-only inspection first. For automation, use the installed Blender Python API or a confirmed MCP tool; do not infer that an MCP server is connected.
3. Save edits to an explicitly scoped output or make a verified backup before overwriting. Do not batch-edit assets without a bounded list and a dry run.
4. For Unity exports, check scale, transforms, hierarchy, materials, rig/animation requirements, and the project's import settings where available.
5. Reopen or parse the output to verify it exists and is readable. Distinguish structural checks from visual review in Blender.

Tools: installed Blender executable/API; Blender MCP only when its live tools are present. No dependency installation is implied.

Done when the intended asset operation is verified and source/output paths and validation limits are clear.
