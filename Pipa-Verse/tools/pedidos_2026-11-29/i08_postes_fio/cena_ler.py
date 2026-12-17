# i08: lê a cena fonte ReeloCity.unity (sem Unity) -> cena.pkl: GameObjects (nome, caminho, ativo, posição mundo) + PrefabInstances
import re, pickle, sys, numpy as np
F = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
def q2m(x, y, z, w):
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def v3(s): return [float(a) for a in re.findall(r"[xyzw]: (-?[\d.eE+-]+)", s)]
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n", re.M)
parts = cab.split(open(F, encoding="utf-8", errors="replace").read())
gos, trs, pis, strip_tr = {}, {}, {}, {}
for k in range(1, len(parts), 4):
    tp, i, st, b = parts[k], parts[k + 1], parts[k + 2], parts[k + 3]
    if tp == "1" and not st:
        m = re.search(r"m_Name: (.*)", b); a = re.search(r"m_IsActive: (\d)", b)
        gos[i] = (m.group(1).strip() if m else "", a.group(1) == "1" if a else True)
    elif tp == "4" and not st:
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1); fa = re.search(r"m_Father: \{fileID: (-?\d+)\}", b).group(1)
        M = np.eye(4); M[:3, :3] = q2m(*v3(re.search(r"m_LocalRotation: \{.*\}", b).group(0))) * np.array(v3(re.search(r"m_LocalScale: \{.*\}", b).group(0)))
        M[:3, 3] = v3(re.search(r"m_LocalPosition: \{.*\}", b).group(0)); trs[i] = (g, fa, M)
    elif tp == "4" and st:
        pi = re.search(r"m_PrefabInstance: \{fileID: (-?\d+)\}", b); strip_tr[i] = pi.group(1) if pi else None
    elif tp == "1001":
        par = re.search(r"m_TransformParent: \{fileID: (-?\d+)\}", b); src = re.search(r"m_SourcePrefab: \{fileID: (-?\d+), guid: (\w+)", b)
        mods = re.findall(r"- target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n\s+propertyPath: (.*)\n\s+value: (.*)\n", b)
        pis[i] = dict(pai=par.group(1) if par else "0", guid=src.group(2) if src else None, mods=mods)
pickle.dump(dict(gos=gos, trs=trs, pis=pis, strip_tr=strip_tr), open(sys.argv[1] if len(sys.argv) > 1 else "cena.pkl", "wb"))
print(len(gos), "GO", len(trs), "TR", len(pis), "prefab inst")
