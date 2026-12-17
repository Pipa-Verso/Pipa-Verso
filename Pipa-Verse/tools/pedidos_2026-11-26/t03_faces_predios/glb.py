# Leitor mínimo de .glb (só leitura): triângulos por nó/primitiva no espaço do arquivo (glTF, Y para cima).
import json, struct, numpy as np
NC = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NT = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
def ler(path):
    b = open(path, "rb").read(); assert b[:4] == b"glTF"
    off = 12; js = None; bin_ = None
    while off < len(b):
        ln, tp = struct.unpack_from("<II", b, off); off += 8
        if tp == 0x4E4F534A: js = json.loads(b[off:off + ln])
        elif tp == 0x004E4942: bin_ = b[off:off + ln]
        off += ln
    return js, bin_
def acc(js, bin_, i):
    a = js["accessors"][i]; bv = js["bufferViews"][a["bufferView"]]
    dt = np.dtype(NC[a["componentType"]]); n = NT[a["type"]]
    o = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    st = bv.get("byteStride", 0) or dt.itemsize * n
    raw = np.frombuffer(bin_, dtype=np.uint8, count=st * (a["count"] - 1) + dt.itemsize * n, offset=o)
    out = np.lib.stride_tricks.as_strided(raw, shape=(a["count"], dt.itemsize * n), strides=(st, 1)).copy()
    return out.view(dt).reshape(a["count"], n).astype(np.float64)
def mat_no(nd):
    if "matrix" in nd: return np.array(nd["matrix"]).reshape(4, 4).T
    t = np.array(nd.get("translation", [0, 0, 0])); x, y, z, w = nd.get("rotation", [0, 0, 0, 1]); s = np.array(nd.get("scale", [1, 1, 1]))
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    M = np.eye(4); M[:3, :3] = R * s; M[:3, 3] = t; return M
def triangulos(path):
    """-> lista de dict(no, malha, prim, material, tris (N,3,3) em espaço do arquivo, frente = anti-horário)"""
    js, bin_ = ler(path); out = []
    def anda(ni, P):
        nd = js["nodes"][ni]; M = P @ mat_no(nd)
        if "mesh" in nd:
            me = js["meshes"][nd["mesh"]]
            for pi, pr in enumerate(me["primitives"]):
                if pr.get("mode", 4) != 4: continue
                pos = acc(js, bin_, pr["attributes"]["POSITION"])
                idx = acc(js, bin_, pr["indices"]).astype(np.int64).reshape(-1, 3) if "indices" in pr else np.arange(len(pos)).reshape(-1, 3)
                p = (np.c_[pos, np.ones(len(pos))] @ M.T)[:, :3]
                t = p[idx]
                if np.linalg.det(M[:3, :3]) < 0: t = t[:, ::-1]
                mat = js["materials"][pr["material"]].get("name", "?") if "material" in pr else "-"
                # como o glTFast importa: x espelhado e ordem invertida, sem a matriz do nó (vai no GameObject)
                loc = (pos * [-1, 1, 1])[idx][:, ::-1]
                out.append(dict(nprim=len(me['primitives']), local=loc, idx=idx, pos=pos, M=M, no=nd.get("name", str(ni)), no_i=ni, malha=me.get("name", str(nd["mesh"])), malha_i=nd["mesh"], prim=pi, material=mat, tris=t))
        for c in nd.get("children", []): anda(c, M)
    sc = js["scenes"][js.get("scene", 0)]
    for r in sc["nodes"]: anda(r, np.eye(4))
    return out
