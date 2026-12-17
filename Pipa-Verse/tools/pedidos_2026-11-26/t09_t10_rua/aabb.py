import os, re, pickle, json, struct, numpy as np
from mundo import *
mapa = pickle.load(open("guids.pkl", "rb"))
AB = {}
for g, p in mapa.items():
    try:
        if p.endswith(".asset"):
            with open(p, "rb") as f:
                f.seek(0, 2); n = f.tell(); f.seek(max(0, n - 6000)); t = f.read().decode("utf-8", "ignore")
            m = re.search(r"m_LocalAABB:\n\s+m_Center: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}\n\s+m_Extent: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}", t)
            if m: v = [float(x) for x in m.groups()]; AB[g] = (np.array(v[:3]), np.array(v[3:]))
        elif p.endswith(".glb"):
            with open(p, "rb") as f:
                f.read(12); L, T = struct.unpack("<II", f.read(8)); js = json.loads(f.read(L))
            mn = np.full(3, 1e9); mx = np.full(3, -1e9)
            for a in js.get("accessors", []):
                if a.get("type") == "VEC3" and "min" in a and a.get("componentType") == 5126:
                    mn = np.minimum(mn, a["min"]); mx = np.maximum(mx, a["max"])
            AB[g] = ((mn+mx)/2*np.array([-1,1,1]), (mx-mn)/2)
    except Exception as e: print("erro", p, e)
pickle.dump(AB, open("aabb.pkl", "wb")); print(len(AB))
