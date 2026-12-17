# P05 (23/11): leitor mínimo de .glb (só leitura) — nós, malhas, posições por primitiva e material.
import json, struct, numpy as np
CT = {5126: np.float32, 5123: np.uint16, 5125: np.uint32, 5121: np.uint8}
NC = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
class Glb:
    def __init__(s, caminho):
        b = open(caminho, "rb").read()
        jl = struct.unpack("<I", b[12:16])[0]; s.J = json.loads(b[20:20 + jl])
        o = 20 + jl; bl = struct.unpack("<I", b[o:o + 4])[0]; s.bin = b[o + 8:o + 8 + bl]
    def acc(s, i):
        a = s.J["accessors"][i]; bv = s.J["bufferViews"][a["bufferView"]]
        dt = CT[a["componentType"]]; n = NC[a["type"]]; off = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        st = bv.get("byteStride", 0); isz = np.dtype(dt).itemsize * n
        if st and st != isz:
            raw = np.frombuffer(s.bin, np.uint8, a["count"] * st, off).reshape(a["count"], st)[:, :isz]
            return np.frombuffer(raw.tobytes(), dt).reshape(a["count"], n)
        return np.frombuffer(s.bin, dt, a["count"] * n, off).reshape(a["count"], n)
    def prims(s, mi):
        "lista de (nome_material, posições Nx3) da malha mi"
        out = []
        for p in s.J["meshes"][mi]["primitives"]:
            mat = s.J["materials"][p["material"]]["name"] if "material" in p else ""
            out.append((mat, s.acc(p["attributes"]["POSITION"]).astype(np.float64)))
        return out
def quat_mat(q):
    x, y, z, w = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
