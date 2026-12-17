# L02 (01/12/2026): lê a cena ReeloCity.unity DO DISCO, em fluxo (linha a linha, sem carregar o arquivo inteiro)
# -> cena02.pkl: GameObjects (nome, ativo), Transforms (go, pai, local), PrefabInstances (pai, guid, mods), MeshFilter (go -> malha)
import re, pickle, sys
F = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
cab = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?")
gos, trs, pis, strip_tr, mf = {}, {}, {}, {}, {}
def v3(s): return [float(a) for a in re.findall(r"[xyzw]: (-?[\d.eE+-]+)", s)]
def fecha(tp, i, st, L):
    if tp is None: return
    b = "".join(L)
    if tp == "1" and not st:
        m = re.search(r"m_Name: (.*)", b); a = re.search(r"m_IsActive: (\d)", b)
        gos[i] = (m.group(1).strip() if m else "", a.group(1) == "1" if a else True)
    elif tp == "4" and not st:
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b).group(1); fa = re.search(r"m_Father: \{fileID: (-?\d+)\}", b).group(1)
        r = v3(re.search(r"m_LocalRotation: \{.*\}", b).group(0)); p = v3(re.search(r"m_LocalPosition: \{.*\}", b).group(0))
        s = v3(re.search(r"m_LocalScale: \{.*\}", b).group(0)); trs[i] = (g, fa, p, r, s)
    elif tp == "4" and st:
        pi = re.search(r"m_PrefabInstance: \{fileID: (-?\d+)\}", b); strip_tr[i] = pi.group(1) if pi else None
    elif tp == "33" and not st:
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", b); m = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", b)
        if g and m: mf[g.group(1)] = (m.group(1), m.group(2))
    elif tp == "1001":
        par = re.search(r"m_TransformParent: \{fileID: (-?\d+)\}", b); src = re.search(r"m_SourcePrefab: \{fileID: (-?\d+), guid: (\w+)", b)
        mods = re.findall(r"- target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n\s+propertyPath: (.*)\n\s+value: (.*)\n", b)
        rem = re.findall(r"- \{fileID: (-?\d+), guid: \w+, type: 3\}", b.split("m_RemovedGameObjects:")[1].split("m_AddedGameObjects")[0]) if "m_RemovedGameObjects:" in b else []
        pis[i] = dict(pai=par.group(1) if par else "0", guid=src.group(2) if src else None, mods=mods, removidos=rem)
tp = i = st = None; L = []
with open(F, encoding="utf-8", errors="replace") as f:
    for ln in f:
        m = cab.match(ln)
        if m:
            fecha(tp, i, st, L); tp, i, st = m.group(1), m.group(2), bool(m.group(3)); L = []
        else:
            if tp in ("1", "4", "33", "1001"): L.append(ln)
fecha(tp, i, st, L)
pickle.dump(dict(gos=gos, trs=trs, pis=pis, strip_tr=strip_tr, mf=mf), open(sys.argv[1] if len(sys.argv) > 1 else "cena02.pkl", "wb"))
print(len(gos), "GO", len(trs), "TR", len(pis), "prefab inst", len(mf), "MeshFilter")
