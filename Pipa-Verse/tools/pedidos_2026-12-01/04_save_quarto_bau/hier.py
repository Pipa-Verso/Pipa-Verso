# Hierarquia (texto) de uma cena .unity: raizes + subarvore de um nome. Uso: python hier.py cena.unity [nome] [nivel]
import re, sys, collections
cena = sys.argv[1]; alvo = sys.argv[2] if len(sys.argv) > 2 else None; maxn = int(sys.argv[3]) if len(sys.argv) > 3 else 3
txt = open(cena, encoding="utf-8").read()
bl = re.split(r"^--- !u!(\d+) &(-?\d+).*$", txt, flags=re.M)
nome, ativo, trgo, pai, gotr, pos = {}, {}, {}, {}, {}, {}
for i in range(1, len(bl), 3):
    c, f, b = bl[i], bl[i+1], bl[i+2]
    if c == "1":
        m = re.search(r"m_Name: (.*)", b); nome[f] = m.group(1).strip() if m else "?"
        m = re.search(r"m_IsActive: (\d)", b); ativo[f] = m.group(1) if m else "?"
    elif c in ("4", "224"):
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b); p = re.search(r"m_Father: \{fileID: (-?\d+)\}", b)
        if not g or not p: continue
        trgo[f] = g.group(1); pai[f] = p.group(1); gotr[g.group(1)] = f
        m = re.search(r"m_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", b)
        pos[f] = tuple(float(v) for v in m.groups()) if m else None
fil = collections.defaultdict(list)
for t, p in pai.items(): fil[p].append(t)
def n(t): g = trgo.get(t); return f"{nome.get(g,'?')} (ativo={ativo.get(g,'?')}) pos={pos.get(t)}"
def cnt(t): return 1 + sum(cnt(c) for c in fil[t])
def mostrar(t, lv):
    print("  " * lv + f"- {n(t)} [{cnt(t)}]")
    if lv < maxn:
        for c in fil[t]: mostrar(c, lv + 1)
if alvo:
    for g, nm in nome.items():
        if nm == alvo and g in gotr: mostrar(gotr[g], 0)
else:
    for r in fil["0"]: mostrar(r, 0) if maxn > 0 else print(n(r))
