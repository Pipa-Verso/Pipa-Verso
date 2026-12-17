# T12b: lê a cena FONTE ReeloCity.unity do disco (sem Unity) e lista todo objeto cujo MeshRenderer usa material de CABO de rede
# (Cabo_BT/MT/telecom de ReeloCity/Materiais, MapaBlender/Materiais e RE_Fiacao/RE_Ramais), com caminho e se é filho de prefab.
import re, collections, pickle, sys, os
F = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
MATS = {}
import glob
for m in glob.glob(A + "Cenario/**/*.mat.meta", recursive=True):
    n = os.path.basename(m)[:-9]
    if re.match(r"(Cabo_|LT_Cabo|SE_Cabo)", n):
        g = re.search(r"guid: (\w+)", open(m, encoding="utf-8").read()).group(1); MATS[g] = m[len(A):-9].replace("\\", "/")
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n", re.M)
t = open(F, encoding="utf-8", errors="replace").read(); parts = cab.split(t)
gos, trs, mrs, pinst = {}, {}, {}, {}
for k in range(1, len(parts), 4):
    tp, i, strip, b = parts[k], parts[k + 1], parts[k + 2], parts[k + 3]
    if tp == "1" and not strip:
        m = re.search(r"m_Name: (.*)", b); gos[i] = m.group(1).strip() if m else ""
    elif tp == "4" and not strip:
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1); fa = re.search(r"m_Father: \{fileID: (-?\d+)\}", b).group(1)
        trs[i] = (g, fa)
    elif tp == "23" and not strip:
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1)
        ms = re.findall(r"guid: (\w+)", b.split("m_Materials:")[1].split("m_")[0]) if "m_Materials:" in b else []
        mrs[g] = ms
    elif tp == "1001":
        m = re.search(r"m_TransformParent: \{fileID: (-?\d+)\}", b); src = re.search(r"m_SourcePrefab: \{fileID: -?\d+, guid: (\w+)", b)
        # nomes sobrescritos
        nm = re.search(r"propertyPath: m_Name\n\s+value: (.*)", b)
        pinst[i] = (m.group(1) if m else "0", src.group(1) if src else None, nm.group(1).strip() if nm else None, b.count("guid: "))
g2t = {v[0]: k for k, v in trs.items()}
def caminho(ti):
    n = []
    while ti in trs: n.append(gos.get(trs[ti][0], "?")); ti = trs[ti][1]
    return "/".join(n[::-1])
out = []
for g, ms in mrs.items():
    hit = [MATS[x] for x in ms if x in MATS]
    if not hit or g not in gos: continue
    out.append((caminho(g2t[g]) if g in g2t else gos[g], hit))
c = collections.Counter()
for cam, hit in out: c[re.sub(r"\d+", "N", cam.rsplit("/", 1)[0]) + " :: " + re.sub(r"\d+", "N", cam.rsplit("/", 1)[-1]) + " :: " + ",".join(sorted({h.split("/")[-2] for h in hit}))] += 1
for k, v in c.most_common(): print(v, k)
# instâncias de prefab de .glb de rede
print("--- instâncias de prefab (fonte) com guid de modelo de rede:")
gl = {}
for m in glob.glob(A + "Cenario/**/*.glb.meta", recursive=True) + glob.glob(A + "Cenario/**/*.fbx.meta", recursive=True):
    gl[re.search(r"guid: (\w+)", open(m, encoding="utf-8").read()).group(1)] = m[len(A):-5]
cc = collections.Counter()
for i, (pa, src, nm, n) in pinst.items():
    p = gl.get(src, "?")
    if re.search(r"(?i)(fia|fio|cabo|ramal|rede|energ|poste|LT_)", p): cc[(p, nm)] += 1
for k, v in cc.most_common(): print(v, k)
pickle.dump(out, open("fonte_cabos.pkl", "wb"))
