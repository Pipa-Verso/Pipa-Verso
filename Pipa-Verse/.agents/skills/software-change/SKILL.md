---
name: software-change
description: Implement a scoped software change, refactor, or bug fix in an existing repository. Use when code must be modified; first map the relevant code and tests, preserve local patterns, and verify proportionally.
---

# Software change

1. Restate the requested behavior internally and locate the smallest relevant implementation, callers, and tests.
2. Check repository instructions and working-tree changes. Keep unrelated edits intact.
3. Choose the smallest compatible change; do not broaden requirements or introduce dependencies without evidence.
4. Add or update focused tests when appropriate. Run the narrowest relevant verification, then inspect the final diff.
5. Report implementation and actual verification separately. If a test/build is unavailable or skipped, say so.

Tools: repository search, version control, and the existing project test/build commands. No external dependency is required by this skill.

Done when the requested behavior is implemented, relevant checks have evidence, and the diff contains no accidental unrelated change.
