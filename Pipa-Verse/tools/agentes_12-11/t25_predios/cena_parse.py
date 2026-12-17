# t25: lê ReeloCity.unity do disco e monta hierarquia com posição mundial (só leitura)
import re, sys, json, math, pickle
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
txt = open(P, encoding="utf-8", errors="replace").read()
docs = re.split(r"^--- !u!(\d+) &(\d+)( stripped)?\n", txt, flags=re.M)
go, tr, pi, mf = {}, {}, {}, {}
def v3(s):
    m = re.search(r"\{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)(?:, w: ([-\d.eE]+))?\}", s)
    return [float(g) for g in m.groups() if g is not None] if m else None
for i in range(1, len(docs), 4):
    t, fid, strip, body = docs[i], docs[i+1], docs[i+2], docs[i+3]
    if t == "1":
        m = re.search(r"m_Name: (.*)", body); go[fid] = {"name": m.group(1) if m else "?", "pi": None}
        m = re.search(r"m_PrefabInstance: \{fileID: (\d+)", body)
        if m and m.group(1) != "0": go[fid]["pi"] = m.group(1)
    elif t in ("4", "224"):
        d = {"go": None, "father": "0", "pos": [0,0,0], "rot": [0,0,0,1], "scl": [1,1,1], "pi": None, "strip": bool(strip)}
        m = re.search(r"m_GameObject: \{fileID: (\d+)", body); d["go"] = m.group(1) if m else None
        m = re.search(r"m_Father: \{fileID: (\d+)", body); d["father"] = m.group(1) if m else "0"
        m = re.search(r"m_PrefabInstance: \{fileID: (\d+)", body); d["pi"] = m.group(1) if m and m.group(1)!="0" else None
        for k, key in (("pos","m_LocalPosition"),("rot","m_LocalRotation"),("scl","m_LocalScale")):
            m = re.search(key + r": (\{[^}]*\})", body)
            if m: d[k] = v3(m.group(1))
        tr[fid] = d
    elif t == "1001":
        d = {"parent": None, "mods": [], "src": None}
        m = re.search(r"m_TransformParent: \{fileID: (\d+)", body); d["parent"] = m.group(1) if m else "0"
        m = re.search(r"m_SourcePrefab: \{fileID: \d+, guid: (\w+)", body); d["src"] = m.group(1) if m else None
        for mm in re.finditer(r"- target: \{fileID: (\d+), guid: \w+, type: \d+\}\n\s+propertyPath: (.*)\n\s+value: (.*)", body):
            d["mods"].append((mm.group(1), mm.group(2), mm.group(3)))
        pi[fid] = d
    elif t == "33":
        m = re.search(r"m_GameObject: \{fileID: (\d+)", body); g = m.group(1) if m else None
        m = re.search(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+)", body)
        if m: mf[g] = (m.group(1), m.group(2))
pickle.dump({"go": go, "tr": tr, "pi": pi, "mf": mf}, open(sys.argv[1], "wb"))
print(len(go), len(tr), len(pi), len(mf))
