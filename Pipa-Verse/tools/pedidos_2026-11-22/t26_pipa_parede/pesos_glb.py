# T26 (23/11): mede no .glb (sem Unity/Blender) os pesos da pele das caudas: para cada malha com pele, quais ossos pesam em cada
# vértice, a que distância (na pose de ligação) e se há peso em osso fora das cadeias cNN_KK.
import json, struct, sys, re
import numpy as np

def ler(path):
    b = open(path, "rb").read()
    assert b[:4] == b"glTF"
    off = 12; js = None; bin_ = None
    while off < len(b):
        ln, tp = struct.unpack_from("<II", b, off); off += 8
        if tp == 0x4E4F534A: js = json.loads(b[off:off + ln])
        elif tp == 0x004E4942: bin_ = b[off:off + ln]
        off += ln
    return js, bin_

NC = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NT = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
def acc(js, bin_, i):
    a = js["accessors"][i]; bv = js["bufferViews"][a["bufferView"]]
    dt = np.dtype(NC[a["componentType"]]); n = NT[a["type"]]
    o = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    st = bv.get("byteStride", 0) or dt.itemsize * n
    raw = np.frombuffer(bin_, dtype=np.uint8, count=st * (a["count"] - 1) + dt.itemsize * n, offset=o)
    out = np.lib.stride_tricks.as_strided(raw, shape=(a["count"], dt.itemsize * n), strides=(st, 1)).copy()
    arr = out.view(dt).reshape(a["count"], n).astype(np.float64)
    if a.get("normalized") and dt != np.float32: arr = arr / np.iinfo(dt).max
    return arr

def mat_no(nd):
    if "matrix" in nd: return np.array(nd["matrix"]).reshape(4, 4).T
    t = np.array(nd.get("translation", [0, 0, 0])); r = nd.get("rotation", [0, 0, 0, 1]); s = np.array(nd.get("scale", [1, 1, 1]))
    x, y, z, w = r
    R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    M = np.eye(4); M[:3, :3] = R * s; M[:3, 3] = t
    return M

def main(path):
    js, bin_ = ler(path)
    nodes = js["nodes"]
    pai = {}
    for i, nd in enumerate(nodes):
        for c in nd.get("children", []): pai[c] = i
    def mundo(i):
        M = mat_no(nodes[i])
        while i in pai: i = pai[i]; M = mat_no(nodes[i]) @ M
        return M
    padrao = re.compile(r"^c\d\d_\d\d$")
    print(path)
    for ni, nd in enumerate(nodes):
        if "skin" not in nd or "mesh" not in nd: continue
        sk = js["skins"][nd["skin"]]; juntas = sk["joints"]
        nomes = [nodes[j].get("name", str(j)) for j in juntas]
        ibm = acc(js, bin_, sk["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1) if "inverseBindMatrices" in sk else None
        # posição do osso na pose de ligação (espaço da malha) = inversa(IBM) * origem
        posJ = np.array([np.linalg.inv(m)[:3, 3] for m in ibm]) if ibm is not None else np.array([mundo(j)[:3, 3] for j in juntas])
        fora = [n for n in nomes if not padrao.match(n)]
        print(f"\n== malha '{nd.get('name')}' : {len(juntas)} ossos; fora das cadeias cNN_KK: {fora[:12]}{'...' if len(fora) > 12 else ''}")
        for pr in js["meshes"][nd["mesh"]]["primitives"]:
            at = pr["attributes"]
            if "JOINTS_0" not in at: continue
            P = acc(js, bin_, at["POSITION"]); J = acc(js, bin_, at["JOINTS_0"]).astype(int); W = acc(js, bin_, at["WEIGHTS_0"])
            n = len(P)
            # distância de cada vértice ao osso de maior peso e ao osso pesado mais longe
            dist_max = np.zeros(n); dist_top = np.zeros(n); fora_peso = np.zeros(n)
            for k in range(4):
                d = np.linalg.norm(P - posJ[J[:, k]], axis=1)
                pesa = W[:, k] > 0.01
                dist_max = np.where(pesa, np.maximum(dist_max, d), dist_max)
                fora_peso += np.where(np.array([not padrao.match(nomes[j]) for j in J[:, k]]), W[:, k], 0)
            top = np.argmax(W, axis=1); dist_top = np.linalg.norm(P - posJ[J[np.arange(n), top]], axis=1)
            print(f"  {n} vértices; distância ao osso de MAIOR peso: mediana {np.median(dist_top):.3f} m, máx {dist_top.max():.3f} m")
            print(f"  distância ao osso pesado (>1%) mais LONGE: mediana {np.median(dist_max):.3f}, p99 {np.percentile(dist_max, 99):.3f}, máx {dist_max.max():.3f} m")
            print(f"  vértices com peso em osso fora das cadeias: {(fora_peso > 0.01).sum()} (peso médio nesses {fora_peso[fora_peso > 0.01].mean() if (fora_peso > 0.01).any() else 0:.2f})")
            ruins = np.argsort(-dist_top)[:6]
            for v in ruins:
                ps = ", ".join(f"{nomes[J[v, k]]}:{W[v, k]:.2f}@{np.linalg.norm(P[v] - posJ[J[v, k]]):.2f}m" for k in range(4) if W[v, k] > 0.01)
                print(f"    v{v} pos {np.round(P[v], 2)} -> {ps}")
            # quantos vértices têm o osso de maior peso a mais de 0,3 m
            print(f"  vértices com o osso de maior peso a > 0,3 m: {(dist_top > 0.3).sum()}  > 1 m: {(dist_top > 1).sum()}")
        # raio das cadeias e comprimento
        cad = {}
        for j, nm in zip(range(len(juntas)), nomes):
            if padrao.match(nm): cad.setdefault(nm[:3], []).append(posJ[j])
        for c, ps in sorted(cad.items()):
            ps = np.array(ps); print(f"  cadeia {c}: {len(ps)} ossos, extensão {np.ptp(ps, axis=0).round(2)}")

if __name__ == "__main__":
    for p in sys.argv[1:]: main(p)
