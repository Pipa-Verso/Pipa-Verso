# Índice em streaming da cena (YAML): GO, Transform, MeshFilter, MeshRenderer, colisores. Pouca RAM.
import re, sys, pickle
CENA = sys.argv[1]; SAIDA = sys.argv[2]
GO, TR, MF, MR, COL, PI = {}, {}, {}, {}, [], {}
hdr = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?")
def f3(s): return tuple(float(x) for x in re.findall(r"[xyzw]: ([-\deE.+]+)", s))
def proc(cls, fid, strip, L):
    body = "".join(L)
    g = re.search(r"m_GameObject: \{fileID: (-?\d+)", body); g = g.group(1) if g else None
    if cls == "1":
        n = re.search(r"m_Name: (.*)", body); a = re.search(r"m_IsActive: (\d)", body)
        GO[fid] = dict(nome=n.group(1).strip() if n else "", ativo=a.group(1) if a else "?", comps=re.findall(r"component: \{fileID: (-?\d+)", body), layer=(re.search(r"m_Layer: (\d+)", body) or [0,"0"])[1] if not strip else "?")
    elif cls in ("4","224"):
        p = re.search(r"m_LocalPosition: (\{[^}]*\})", body); r = re.search(r"m_LocalRotation: (\{[^}]*\})", body); s = re.search(r"m_LocalScale: (\{[^}]*\})", body)
        fa = re.search(r"m_Father: \{fileID: (-?\d+)", body); pip = re.search(r"m_PrefabInstance: \{fileID: (-?\d+)", body)
        TR[fid] = dict(go=g, p=f3(p.group(1)) if p else None, r=f3(r.group(1)) if r else None, s=f3(s.group(1)) if s else None, pai=fa.group(1) if fa else None, pi=pip.group(1) if pip else None, stripped=bool(strip))
    elif cls == "33":
        m = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", body)
        if g and m: MF[g] = (m.group(1), m.group(2))
    elif cls == "23":
        e = re.search(r"m_Enabled: (\d)", body)
        if g: MR[g] = e.group(1) if e else "?"
    elif cls in ("64","65","135","136"):
        e = re.search(r"m_Enabled: (\d)", body); t = re.search(r"m_IsTrigger: (\d)", body)
        d = dict(cls=cls, fid=fid, go=g, en=e.group(1) if e else "?", trig=t.group(1) if t else "?")
        if cls == "64":
            m = re.search(r"m_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?", body); d["mesh"] = (m.group(1), m.group(2)) if m else None
            c = re.search(r"m_Convex: (\d)", body); d["convex"] = c.group(1) if c else "?"
        if cls == "65":
            sz = re.search(r"m_Size: (\{[^}]*\})", body); ce = re.search(r"m_Center: (\{[^}]*\})", body)
            d["size"] = f3(sz.group(1)) if sz else None; d["center"] = f3(ce.group(1)) if ce else None
        COL.append(d)
    elif cls == "1001":
        src = re.search(r"m_SourcePrefab: \{fileID: \d+, guid: (\w+)", body); pa = re.search(r"m_TransformParent: \{fileID: (-?\d+)", body)
        mods = re.findall(r"- target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n\s+propertyPath: (.*)\n\s+value: (.*)\n", body)
        rem = re.findall(r"m_RemovedComponents:(.*?)m_", body, re.S)
        PI[fid] = dict(src=src.group(1) if src else None, pai=pa.group(1) if pa else None, mods=[m for m in mods if m[1].startswith(("m_Local","m_IsActive","m_Enabled","m_Mesh","m_Name"))])
cur = None; L = []
with open(CENA, encoding="utf-8", errors="replace") as f:
    for line in f:
        m = hdr.match(line)
        if m:
            if cur: proc(*cur, L)
            cur = (m.group(1), m.group(2), m.group(3)); L = []
        else: L.append(line)
    if cur: proc(*cur, L)
pickle.dump(dict(GO=GO, TR=TR, MF=MF, MR=MR, COL=COL, PI=PI), open(SAIDA, "wb"))
print("GO", len(GO), "TR", len(TR), "MF", len(MF), "MR", len(MR), "COL", len(COL), "PI", len(PI))
