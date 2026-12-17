# T02 (26/11): censo PELO DISCO dos renderizadores de cabo nas cenas de setor e na fonte — o que o FiosLod NÃO engrossa.
# FiosLod.cs pula: material que não começa com Cabo_/CF_Fio (linha 67), malha não legível ou "Combined Mesh" (131),
# cabo com LODGroup no PAI e nome que não é LODn (85-87). Aqui conta cada caso, por cena e por nome.
import re, glob, os, sys, collections, json
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"
mat = {}
for m in glob.glob(U + "**/*.mat.meta", recursive=True):
    for l in open(m, encoding="utf-8", errors="replace"):
        if l.startswith("guid:"): mat[l.split()[1]] = os.path.basename(m)[:-9]; break
# legibilidade das malhas .asset (guid -> IsReadable)
leg = {}
for a in glob.glob(U + "PipaVerse/Cenario/RedeEletrica/**/*.asset", recursive=True) + glob.glob(U + "PipaVerse/Cenario/LowPoly_Predios/Fios/*.asset"):
    g = next((l.split()[1] for l in open(a + ".meta", encoding="utf-8") if l.startswith("guid:")), None)
    tx = open(a, encoding="utf-8", errors="replace").read(4000)
    m = re.search(r"m_IsReadable: (\d)", tx); leg[g] = (m.group(1) if m else "?", os.path.basename(a))
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n", re.M)
RXN = re.compile(r"^(Fios?_|Ramal_|Cabo|Fiacao|Fio)", re.I)
res = collections.Counter(); exemplos = collections.defaultdict(list)
cenas = sorted(glob.glob(U + "PipaVerse/Gerado/Cidade/Setores/*.unity")) + [U + "PipaVerse/Cenas/ReeloCity.unity"]
if len(sys.argv) > 1: cenas = cenas[: int(sys.argv[1])]
for f in cenas:
    tx = open(f, encoding="utf-8", errors="replace").read()
    if not re.search(r"m_Name: (Fios?_|Ramal_|Cabo|Fio)", tx): continue
    P = cab.split(tx); go, comp, pai, tr = {}, collections.defaultdict(dict), {}, {}
    for k in range(1, len(P), 4):
        tp, i, st, b = P[k], P[k + 1], P[k + 2], P[k + 3]
        if st: continue
        if tp == "1":
            m = re.search(r"m_Name: (.*)", b); fl = re.search(r"m_StaticEditorFlags: (\d+)", b)
            go[i] = (m.group(1).strip() if m else "", int(fl.group(1)) if fl else 0)
        else:
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b)
            if not g: continue
            comp[g.group(1)][tp] = b
            if tp == "4": tr[g.group(1)] = re.search(r"m_Father: \{fileID: (-?\d+)\}", b).group(1); tr["t" + i] = g.group(1)
    def go_pai(g):
        fa = tr.get(g); return tr.get("t" + fa) if fa and fa != "0" else None
    cena = os.path.basename(f)[:-6].split("_")[0]
    for g, (nome, flags) in go.items():
        c = comp.get(g, {})
        if "23" not in c or not RXN.match(nome): continue
        mm = re.search(r"m_Materials:\n\s+- \{fileID: \d+(?:, guid: (\w+))?", c["23"])
        mn = mat.get(mm.group(1), "?" + str(mm.group(1))) if mm else "-"
        mesh = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", c.get("33", ""))
        lgp = None; p = go_pai(g); d = 0
        while p and d < 6:
            if "205" in comp.get(p, {}): lgp = go[p][0]; break
            p = go_pai(p); d += 1
        motivo = []
        if not (mn.startswith("Cabo_") or mn.startswith("CF_Fio")): motivo.append("material:" + mn)
        if mesh and mesh.group(2) in leg and leg[mesh.group(2)][0] == "0": motivo.append("nao_legivel")
        if "205" not in c and lgp is not None and not re.match(r"LOD[1-9]", nome): motivo.append("LODGroup_no_pai")
        if flags & 4: motivo.append("static_batching")
        chave = (cena, " ".join(motivo) or "ok")
        res[chave] += 1
        if len(exemplos[chave]) < 4: exemplos[chave].append(f"{os.path.basename(f)}:{nome}")
for k, v in sorted(res.items(), key=lambda kv: -kv[1]): print(v, k, exemplos[k][:3])
