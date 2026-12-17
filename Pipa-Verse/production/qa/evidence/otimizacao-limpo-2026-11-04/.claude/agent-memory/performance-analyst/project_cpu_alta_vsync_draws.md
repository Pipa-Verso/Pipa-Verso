---
name: cpu-alta-vsync-draws
description: Pipa Verse 04/11/2026 — "CPU ms" da build (cpuMainThreadFrameTime) inclui espera do vsync/render thread; custo da Alta escala com desenhos (~1 ms/1000 na render thread)
metadata:
  type: project
---
Na build limpa de 04/11/2026 (RTX 3060 Ti, D3D11, nível Ultra com vSyncCount 1) os quadros saem quantizados em 16,7/33,3/50/66,7 ms (vsync).
Regressão em 333 janelas: render thread = 5 + 1,1 ms por 1000 desenhos (Alta, 14,3k desenhos → 21 ms); thread principal = 21 + 0,6 ms/1000.
GPU Resident Drawer ligado, static batching desligado, mas ainda 14–20k desenhos na Alta (5k no pc-fraco).
**Why:** o "CPU 30 ms" não é só trabalho de script; parte é espera do Present/render thread.
**How to apply:** antes de otimizar scripts, separar espera do vsync (coluna nova "espera Present" do DiagnosticoDesempenho, args -vsync/-lodbias do PerfilGrafico) e atacar desenhos/render thread.
