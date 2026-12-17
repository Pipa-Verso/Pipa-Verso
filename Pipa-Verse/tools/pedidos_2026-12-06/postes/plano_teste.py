# teste rápido do potencial (só geometria): quantos postes de energia saem com "um sim, um não" nas correntes
import sys, math, collections
from rede import *
LMAX = float(sys.argv[1]) if len(sys.argv) > 1 else 72.0; OFF = float(sys.argv[2]) if len(sys.argv) > 2 else 1.5; GULOSO = int(sys.argv[3]) if len(sys.argv) > 3 else 1
def xz(n): return (POS[n]["x"], POS[n]["z"])
def off(a, x, c):
    (ax, az), (xx, xz_), (cx, cz) = xz(a), xz(x), xz(c); L = math.hypot(cx - ax, cz - az) or 1e-6
    return abs((cx - ax) * (az - xz_) - (ax - xx) * (cz - az)) / L
nos = [n for n in POS if POS[n]]
viz = {n: set(VIZ[n]) for n in nos}
fixo = {n for n in nos if len(viz[n]) >= 3 or n.startswith("PosteEnergia_LN_") or n in ("Poste_RE_0914", "Poste_RE_0915")}
sai = {n for n in nos if len(viz[n]) == 0}
vis = set(); corr = []
for s in nos:
    if s in sai or (s not in fixo and len(viz[s]) == 2): continue
    for v in viz[s]:
        if (s, v) in vis: continue
        c = [s, v]; vis.add((s, v)); vis.add((v, s))
        while c[-1] not in fixo and len(viz[c[-1]]) == 2:
            nx = [w for w in viz[c[-1]] if w != c[-2]][0]; vis.add((c[-1], nx)); vis.add((nx, c[-1])); c.append(nx)
            if nx == s: break
        corr.append(c)
n0 = len(sai)
for c in corr:
    if c[0] not in fixo and len(viz[c[0]]) == 1 and (c[-1] in fixo or len(viz[c[-1]]) != 1): c.reverse()
    folha_fim = c[-1] not in fixo and len(viz[c[-1]]) == 1 and not (len(viz[c[0]]) == 1 and c[0] not in fixo)
    k = c[0]; i = 1
    while i < len(c) - 1 or (folha_fim and i == len(c) - 1):
        if i == len(c) - 1:      # folha na ponta
            sai.add(c[i]); break
        melhor = None
        for j in range(i + 1, len(c)):
            if c[j - 1] in fixo: break
            L = math.dist(xz(k), xz(c[j]))
            if L > LMAX: break
            if all(off(k, c[q], c[j]) <= OFF for q in range(i, j)): melhor = j
        if melhor is None or (GULOSO == 0 and melhor > i + 1): melhor = i + 1 if melhor else None
        if melhor:
            for q in range(i, melhor): sai.add(c[q])
            k = c[melhor]; i = melhor + 1
        else:
            k = c[i]; i += 1
tot = len(nos)
print(f"LMAX {LMAX} OFF {OFF}: saem {len(sai)} de {tot} ({100*len(sai)/tot:.1f} %); correntes {len(corr)}; fixos {len(fixo)}")
