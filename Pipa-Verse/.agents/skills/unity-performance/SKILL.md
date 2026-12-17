---
name: unity-performance
description: Investigate or optimize a measured Unity CPU, GPU, memory, rendering, or loading bottleneck. Use when profiling evidence exists or a profiling workflow is requested; avoid speculative optimization.
---

# Unity performance

1. Confirm editor version, target platform, build configuration, scene, and reproducible workload.
2. Capture or inspect profiler evidence before changing code. Separate CPU, GPU, allocation, memory, and I/O causes; note profiling overhead and missing hardware context.
3. Identify the responsible code/assets and estimate the smallest change. Preserve behavior and serialized data.
4. Compare before/after measurements under equivalent conditions where possible. Without a baseline/device capture, report hypotheses and a measurement plan, not a measured gain.

Tools: Unity Profiler/Frame Debugger or project diagnostics when available. No external dependency required.

Done when the cause has evidence or remains explicitly a hypothesis, and any claimed improvement is measured comparably.
