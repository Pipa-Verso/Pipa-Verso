# -*- coding: utf-8 -*-
"""P04 TORNOZELO: ensaio FORA do Unity da conta de PesNoChaoNpc.LimitarTornozelos (porte exato do C#: ângulo canela×pé − neutro; fora de
−34…+19, gira só o pé no plano canela–pé, Quaternion.AngleAxis(alvo−rel, cross(canela, pé)) aplicado ao vetor do pé). Casos = os tornozelos
MEDIDOS no Play (censos V3/V4: empinadores 24, 41, 45, 47, 58°; −40° para o outro lado) e um dentro da lei (12°, não pode mexer).
Confere: depois, |rel| dentro da LEI (−35…+20), o comprimento do pé não muda e a canela não muda. Imprime MEDIU n casos."""
import sys, math
import numpy as np
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
def ang(a, b): return math.degrees(math.acos(max(-1, min(1, a @ b / np.linalg.norm(a) / np.linalg.norm(b)))))
def eixo_ang(e, th):
    e = e / np.linalg.norm(e); c, s = math.cos(math.radians(th)), math.sin(math.radians(th))
    return c * np.eye(3) + s * np.array([[0, -e[2], e[1]], [e[2], 0, -e[0]], [-e[1], e[0], 0]]) + (1 - c) * np.outer(e, e)
NEUTRO = 100.0; CIMA, BAIXO = 19.0, -34.0
J = np.array([0.0, 0.45, 0.0]); P = np.array([0.0, 0.08, 0.0]); canela = P - J
n = ok = 0
for rel0 in (24, 41, 45, 47, 58, -40, 12):
    # pé feito para ter o ângulo NEUTRO + rel0 com a canela (no plano x-y, ponta para +z)
    alvo_ang = NEUTRO + rel0; base = np.array([0.0, 0.0, 0.14])
    pe = None
    for th in np.arange(-180, 180, 0.01):
        v = eixo_ang(np.array([1.0, 0, 0]), th) @ base
        if abs(ang(canela, v) - alvo_ang) < 0.02 and v[2] > 0: pe = v; break
    rel = ang(canela, pe) - NEUTRO
    alvo = CIMA if rel > CIMA else BAIXO if rel < BAIXO else rel
    novo = pe if abs(alvo - rel) < 0.05 else eixo_ang(np.cross(canela, pe), alvo - rel) @ pe
    rel2 = ang(canela, novo) - NEUTRO; n += 1
    bom = -35 <= rel2 <= 20 and abs(np.linalg.norm(novo) - np.linalg.norm(pe)) < 1e-9 and (abs(rel0 - rel2) < 0.1 if -35 <= rel0 <= 20 else True)
    ok += bom
    print(f"tornozelo medido {rel0:+.0f}° -> depois {rel2:+.1f}° | pé gira {alvo - rel:+.1f}° | comprimento do pé igual: {abs(np.linalg.norm(novo)-np.linalg.norm(pe))<1e-9} | {'PASSA' if bom else 'FALHA'}")
print(f"MEDIU {n} casos | PASSAM {ok}/{n}")
