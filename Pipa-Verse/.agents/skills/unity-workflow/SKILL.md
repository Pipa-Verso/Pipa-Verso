---
name: unity-workflow
description: Work on Unity project structure, C# scripts, editor workflows, scenes, prefabs, assets, tests, or Windows builds. Use for Unity-specific requests and verify the editor version and package APIs from the project.
---

# Unity workflow

1. Confirm the Unity project root and editor version from `ProjectSettings/ProjectVersion.txt`; inspect `Packages/manifest.json` before relying on an API or package.
2. Trace the relevant scripts, scene/prefab references, serialized fields, asmdefs, and existing tests. Treat Unity YAML and binary assets as serialized production data.
3. Make the smallest compatible change. Avoid broad reimports, generated project edits, package upgrades, or scene/prefab rewrites unless requested.
4. Use existing EditMode/PlayMode tests or documented editor/build commands when useful and safe. Report whether a check was a static inspection, test, compile, build, or runtime validation.
5. Inspect changed files and serialized diffs; flag editor-only validation that could not be performed.

Tools: installed Unity editor/CLI if available, repository search, and project test tooling. Unity MCP is optional and must be confirmed connected before use; its mere configuration is not proof of availability.

Done when the scoped change is coherent with the actual project version/packages and available validation evidence is reported accurately.
