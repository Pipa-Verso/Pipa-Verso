# T02 (26/11): os cabos "_1/_2" (submalhas do glTF) das cenas Perto ficam FORA do LODGroup do pai: o FiosLod os pula
# (FiosLod.cs:84-87) e o Unity os desenha a qualquer distância. Conta quantos, material, e se a malha é legível e tem normais.
import re, glob, os, collections
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"
mat = {}
for m in glob.glob(U + "PipaVerse/**/*.mat.meta", recursive=True):
    for l in open(m, encoding="utf-8", errors="replace"):
        if l.startswith("guid:"): mat[l.split()[1]] = os.path.basename(m)[:-9]; break
g2a = {}
for m in glob.glob(U + "PipaVerse/Gerado/MalhasSetor/*.asset.meta") + glob.glob(U + "PipaVerse/Cenario/RedeEletrica/P05/*.asset.meta"):
    for l in open(m, encoding="utf-8"):
        if l.startswith("guid:"): g2a[l.split()[1]] = m[:-5]; break
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n", re.M)
c = collections.Counter(); ex = {}
for f in sorted(glob.glob(U + "PipaVerse/Gerado/Cidade/Setores/Perto_*.unity")):
    tx = open(f, encoding="utf-8", errors="replace").read()
    if "m_Name: Fios" not in tx and "m_Name: Ramal" not in tx: continue
    P = cab.split(tx); B = {}
    for k in range(1, len(P), 4): B[P[k + 1]] = (P[k], P[k + 3])
    comp = collections.defaultdict(dict)
    for i, (tp, b) in B.items():
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b)
        if g and tp != "1": comp[g.group(1)][tp] = (i, b)
    noLod = set()
    for g, cc in comp.items():
        if "205" in cc: noLod |= set(re.findall(r"renderer: \{fileID: (-?\d+)\}", cc["205"][1]))
    for g, cc in comp.items():
        if "23" not in cc or "4" not in cc or "205" in cc: continue
        nome = re.search(r"m_Name: (.*)", B[g][1]).group(1).strip()
        if not re.match(r"(Fios|Ramal)", nome): continue
        fa = re.search(r"m_Father: \{fileID: (-?\d+)\}", cc["4"][1]).group(1)
        if fa not in B: continue
        gp = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", B[fa][1]).group(1)
        if "205" not in comp.get(gp, {}): continue
        dentro = cc["23"][0] in noLod
        mg = re.search(r"m_Materials:\n\s+- \{fileID: \d+, guid: (\w+)", cc["23"][1]); mn = mat.get(mg.group(1), "?") if mg else "-"
        me = re.search(r"m_Mesh: \{fileID: -?\d+, guid: (\w+)", cc.get("33", (0, ""))[1]); a = g2a.get(me.group(1)) if me else None
        leg = nor = "?"
        if a:
            h = open(a, encoding="utf-8").read(6000); leg = re.search(r"m_IsReadable: (\d)", h).group(1)
            ch = re.findall(r"- stream: \d+\n\s+offset: \d+\n\s+format: \d+\n\s+dimension: (\d+)", h); nor = "sim" if len(ch) > 1 and int(ch[1]) == 3 else "nao"
        k = ("no_LOD_do_pai" if dentro else "FORA_do_LOD", mn, "legivel" + leg, "normais_" + nor); c[k] += 1; ex.setdefault(k, os.path.basename(f) + ":" + nome)
for k, v in c.most_common(): print(v, k, ex[k])
print("total", sum(c.values()))
