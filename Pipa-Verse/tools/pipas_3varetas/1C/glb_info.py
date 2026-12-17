# 1C (11/11/2026): resumo de glb (nós com malha, triângulos por malha, ossos por skin, nomes de ossos cNN_KK), sem Blender.
import json, struct, sys, os, re
def info(p):
    b = open(p, "rb").read(); n = struct.unpack_from("<I", b, 12)[0]; j = json.loads(b[20:20 + n])
    acc = j.get("accessors", []); meshes = j.get("meshes", []); nodes = j.get("nodes", [])
    def tris(m):
        t = 0
        for pr in m["primitives"]:
            t += (acc[pr["indices"]]["count"] if "indices" in pr else acc[pr["attributes"]["POSITION"]]["count"]) // 3
        return t
    malhas = {nd["name"]: tris(meshes[nd["mesh"]]) for nd in nodes if "mesh" in nd}
    skins = [len(s["joints"]) for s in j.get("skins", [])]
    ossos = [nodes[k]["name"] for s in j.get("skins", []) for k in s["joints"]]
    cad = sorted({o.split("_")[0] for o in ossos if re.fullmatch(r"c\d\d_\d\d", o)})
    mats = sorted(m.get("name", "") for m in j.get("materials", []))
    return dict(malhas=malhas, tri=sum(malhas.values()), ossos=sum(skins), cadeias=len(cad), raiz="raiz" in ossos, mats=mats)
if __name__ == "__main__":
    out = {}
    for d in sys.argv[2:]:
        for f in sorted(os.listdir(d)):
            if f.endswith(".glb"): out[f] = info(os.path.join(d, f))
    json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1); print(len(out), "glb")
