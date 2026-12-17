---
name: code-review
description: Review a proposed diff or change for concrete correctness defects, security issues, regressions, and missing tests. Use for an independent review; do not implement fixes unless requested.
---

# Code review

1. Read the request and diff, then inspect nearby callers and relevant tests.
2. Prioritize demonstrable defects, unsafe behavior, compatibility breaks, and missing coverage. Ignore style preferences unless they hide a defect.
3. Return findings first, ordered by severity, each with file/line and a concise failure scenario. Distinguish verified behavior from risk.
4. If no actionable finding is supported, state that and describe review scope and checks performed. Do not claim exhaustive proof.

Tools: version control, code search, and focused test inspection. Do not edit files as part of a review-only task.

Done when every finding is actionable and tied to evidence, or the review scope and limitations are clearly stated.
