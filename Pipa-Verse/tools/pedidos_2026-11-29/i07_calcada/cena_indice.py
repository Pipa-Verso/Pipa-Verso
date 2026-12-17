# Índice da ReeloCity.unity (YAML) fora do Unity: GameObjects, Transforms (posição mundial), MeshFilter, PrefabInstance.
import re, sys, pickle, os
CENA = sys.argv[1] if len(sys.argv) > 1 else r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
txt = open(CENA, encoding="utf-8").read()
docs = re.split(r"\n--- !u!(\d+) &(-?\d+)( stripped)?\n", txt)
GO, TR, MF, PI, MR = {}, {}, {}, {}, {}
f3 = lambda s: tuple(float(x) for x in re.findall(r"[xyzw]: ([-\deE.+]+)", s))
for i in range(1, len(docs), 4):
    cls, fid, strip, body = docs[i], docs[i+1], docs[i+2], docs[i+3]
    if cls == "1":
        n = re.search(r"m_Name: (.*)", body); a = re.search(r"m_IsActive: (\d)", body)
        GO[fid] = dict(nome=n.group(1) if n else "", ativo=a.group(1) if a else "?", pi=re.search(r"m_PrefabInstance: \{fileID: (-?\d+)", body).group(1) if not strip else None)
    elif cls in ("4", "224"):
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", body)
        p = re.search(r"m_LocalPosition: (\{[^}]*\})", body); r = re.search(r"m_LocalRotation: (\{[^}]*\})", body); s = re.search(r"m_LocalScale: (\{[^}]*\})", body)
        fa = re.search(r"m_Father: \{fileID: (-?\d+)", body); pip = re.search(r"m_PrefabInstance: \{fileID: (-?\d+)", body)
        TR[fid] = dict(go=g.group(1) if g else None, p=f3(p.group(1)) if p else None, r=f3(r.group(1)) if r else None, s=f3(s.group(1)) if s else None,
                       pai=fa.group(1) if fa else None, pi=pip.group(1) if pip else None, stripped=bool(strip))
    elif cls == "33":
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", body); m = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", body)
        if g and m: MF[g.group(1)] = (m.group(1), m.group(2))
    elif cls == "23":
        g = re.search(r"m_GameObject: \{fileID: (-?\d+)", body); mt = re.findall(r"- \{fileID: (-?\d+), guid: (\w+)", body)
        if g: MR[g.group(1)] = mt
    elif cls == "1001":
        src = re.search(r"m_SourcePrefab: \{fileID: \d+, guid: (\w+)", body); pa = re.search(r"m_TransformParent: \{fileID: (-?\d+)", body)
        mods = re.findall(r"- target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n\s+propertyPath: (.*)\n\s+value: (.*)\n", body)
        PI[fid] = dict(src=src.group(1) if src else None, pai=pa.group(1) if pa else None, mods=mods)
pickle.dump(dict(GO=GO, TR=TR, MF=MF, PI=PI, MR=MR), open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "cena_indice.pkl"), "wb"))
print(len(GO), len(TR), len(MF), len(PI), len(MR))
