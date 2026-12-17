# P05: malha e posição dos postes da Vila (Vila_Rua/Poste_*) numa versão da cena fonte
import re, sys, json
tx = open(sys.argv[1], encoding="utf-8", errors="replace").read()
parts = re.split(r"\n(?=--- !u!)", tx); gos = {}; byid = {}
for b in parts:
    m = re.match(r"--- !u!(\d+) &(-?\d+)", b)
    if not m: continue
    byid[m.group(2)] = (m.group(1), b)
    if m.group(1) == "1":
        n = re.search(r"m_Name: (.*)", b)
        if n and re.fullmatch(r"Poste(_rua)?_\d+(\.\d+)?", n.group(1).strip()): gos[m.group(2)] = n.group(1).strip()
out = {}
for g, n in gos.items():
    comps = re.findall(r"component: \{fileID: (-?\d+)\}", byid[g][1]); mesh = pos = None
    for c in comps:
        tp, b = byid.get(c, (None, ""))
        if tp == "33": mesh = re.search(r"m_Mesh: \{fileID: (-?\d+)", b).group(1)
        if tp == "4": pos = re.search(r"m_LocalPosition: \{(.*?)\}", b).group(1); pai = re.search(r"m_Father: \{fileID: (-?\d+)", b).group(1)
    out.setdefault(n, []).append((mesh, pos))
json.dump(out, open(sys.argv[2], "w"), indent=0); print(len(out))
