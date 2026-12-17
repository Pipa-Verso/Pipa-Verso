import sys, types, numpy as np
sys.modules['bpy'] = types.ModuleType('bpy'); m = types.ModuleType('mathutils'); m.Matrix = object; sys.modules['mathutils'] = m
sys.path.insert(0, '.')
import formas_APROVADO_2026_10_29 as F
rng = np.random.default_rng(7)
P = np.column_stack([rng.uniform(-0.65, 0.65, 4000), rng.uniform(-0.18, 0.16, 4000), rng.uniform(0, 1.5, 4000)])
with open('ref_pontos.txt', 'w') as f:
    for nome, campo in (('menino', F.campo_menino), ('menina', F.campo_menina)):
        D = campo(P)
        for p, d in zip(P, D): f.write(f"{nome} {p[0]:.6f} {p[1]:.6f} {p[2]:.6f} {d[0]:.7f} {d[1]:.7f} {d[2]:.7f}\n")
print('ok', np.abs(F.campo_menino(P)).max())
