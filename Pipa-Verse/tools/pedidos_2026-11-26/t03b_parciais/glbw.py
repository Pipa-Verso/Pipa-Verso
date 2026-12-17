# Leitura com indices e REESCRITA de .glb (glTF 2.0 binario, sem compressao), para o recorte das faces internas do arquivo.
# Ordem das primitivas por no = a mesma do leitor do T03 (glb.triangulos): percurso da cena, so mode 4.
# Gravar: a primitiva editada recebe acessores com os vertices antigos + os novos (posicao/normal/uv interpolados pela
# baricentrica) e indices novos. Acessor usado so por ela = trocado no lugar; acessor compartilhado = acessor NOVO so para ela
# (as outras primitivas nao mudam). O BIN e remontado na mesma ordem dos bufferViews (alinhado a 4 bytes); min/max da posicao
# nao mudam (vertice novo fica dentro de um triangulo que ja existia).
import json, struct, numpy as np
NC = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
NT = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}

def mat_no(nd):
    if "matrix" in nd: return np.array(nd["matrix"]).reshape(4, 4).T
    t = np.array(nd.get("translation", [0, 0, 0])); x, y, z, w = nd.get("rotation", [0, 0, 0, 1]); s = np.array(nd.get("scale", [1, 1, 1]))
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    M = np.eye(4); M[:3, :3] = R * s; M[:3, 3] = t; return M

class Glb:
    def __init__(self, path):
        b = open(path, "rb").read(); assert b[:4] == b"glTF"
        off = 12; self.js = None; self.bin = None
        while off < len(b):
            ln, tp = struct.unpack_from("<II", b, off); off += 8
            if tp == 0x4E4F534A: self.js = json.loads(b[off:off + ln])
            elif tp == 0x004E4942: self.bin = b[off:off + ln]
            off += ln
        self.prims = {}   # nome do no -> [(mesh_i, prim_i)]
        self.espelho = {}  # nome do no -> True se a matriz do no (no arquivo) tem determinante < 0
        js = self.js
        def anda(ni, P=np.eye(4)):
            nd = js["nodes"][ni]; M = P @ mat_no(nd)
            if "mesh" in nd:
                self.espelho[nd.get("name", str(ni))] = bool(np.linalg.det(M[:3, :3]) < 0)
                for pi, pr in enumerate(js["meshes"][nd["mesh"]]["primitives"]):
                    if pr.get("mode", 4) == 4: self.prims.setdefault(nd.get("name", str(ni)), []).append((nd["mesh"], pi))
            for c in nd.get("children", []): anda(c, M)
        for r in js["scenes"][js.get("scene", 0)]["nodes"]: anda(r)
        self.novo = {}   # accessor -> array novo

    def acc(self, i):
        if i in self.novo: return self.novo[i]
        a = self.js["accessors"][i]; bv = self.js["bufferViews"][a["bufferView"]]
        dt = np.dtype(NC[a["componentType"]]); n = NT[a["type"]]
        assert not bv.get("byteStride") or bv["byteStride"] == dt.itemsize * n
        o = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(self.bin, dtype=dt, count=a["count"] * n, offset=o).reshape(a["count"], n).copy()

    def prim(self, no, sub):
        mi, pi = self.prims[no][sub]; return self.js["meshes"][mi]["primitives"][pi]

    def tri_mundo(self, no, sub, k):
        """indices glTF do triangulo k na ordem em que o leitor do T03 da o triangulo no espaco do arquivo (glb.triangulos 'tris')"""
        idx = self.acc(self.prim(no, sub)["indices"]).reshape(-1, 3)[k].astype(np.int64)
        return idx[::-1] if self.espelho[no] else idx

    def editar(self, no, sub, novos_vert, tira, poe):
        """novos_vert: [(i0,i1,i2,w0,w1,w2)] em indices glTF; tira: triangulos locais (ordem T03) que saem;
        poe: triangulos novos [a,b,c] na ordem T03 (indices glTF; >= count = novo)."""
        pr = self.prim(no, sub); js = self.js
        uso = {}
        for m in js["meshes"]:
            for p in m["primitives"]:
                for ac in list(p["attributes"].values()) + [p.get("indices")]: uso[ac] = uso.get(ac, 0) + 1
        def alvo(ac):
            if uso[ac] == 1: return ac
            a = dict(js["accessors"][ac]); js["accessors"].append(a); return len(js["accessors"]) - 1
        I = np.array([v[:3] for v in novos_vert], np.int64).reshape(-1, 3); W = np.array([v[3:] for v in novos_vert], np.float64).reshape(-1, 3)
        nv = None
        for k, ac in list(pr["attributes"].items()):
            A = self.acc(ac).astype(np.float64); assert js["accessors"][ac]["componentType"] == 5126, k
            nv = len(A)
            V = A[I[:, 0]] * W[:, :1] + A[I[:, 1]] * W[:, 1:2] + A[I[:, 2]] * W[:, 2:3]
            if k == "NORMAL": V /= np.maximum(np.linalg.norm(V, axis=1, keepdims=True), 1e-12)
            if k == "TANGENT": V[:, :3] /= np.maximum(np.linalg.norm(V[:, :3], axis=1, keepdims=True), 1e-12); V[:, 3] = A[I[:, 0], 3]
            novo = alvo(ac); self.novo[novo] = np.concatenate([A, V]).astype(np.float32); pr["attributes"][k] = novo
        idx = self.acc(pr["indices"]).reshape(-1, 3).astype(np.int64)
        fora = set(tira); keep = [idx[i] for i in range(len(idx)) if i not in fora]
        add = [np.array(t[::-1], np.int64) for t in poe]   # volta para a ordem glTF
        tot = np.array(keep + add, np.int64).reshape(-1, 3)
        ct = 5123 if nv + len(I) <= 65535 else 5125
        novo = alvo(pr["indices"]); js["accessors"][novo]["componentType"] = ct
        self.novo[novo] = tot.reshape(-1, 1).astype(NC[ct]); pr["indices"] = novo

    def gravar(self, path):
        js = self.js; bvs = js["bufferViews"]; out = bytearray(); novos_bv = []
        # bufferViews: os que nenhum acessor novo substitui ficam com os bytes de antes
        dono = {}
        for i, a in enumerate(js["accessors"]):
            if i in self.novo: continue
            dono.setdefault(a["bufferView"], True)
        mapa = {}
        for bi, bv in enumerate(bvs):
            usados_novos = [i for i in self.novo if js["accessors"][i].get("bufferView") == bi and i < len(js["accessors"])]
            # bufferView mantido se algum acessor nao editado o usa (ou se nao e de acessor: imagens)
            if dono.get(bi) or not any(a.get("bufferView") == bi for a in js["accessors"]):
                while len(out) % 4: out += b"\0"
                o = bv.get("byteOffset", 0); nb = dict(bv); nb["byteOffset"] = len(out); out += self.bin[o:o + bv["byteLength"]]
                mapa[bi] = len(novos_bv); novos_bv.append(nb)
        for i in sorted(self.novo):
            a = js["accessors"][i]; ant = bvs[a["bufferView"]]
            while len(out) % 4: out += b"\0"
            d = self.novo[i].tobytes(); nb = dict(buffer=0, byteOffset=len(out), byteLength=len(d))
            if "target" in ant: nb["target"] = ant["target"]
            out += d; a["_bv"] = len(novos_bv); novos_bv.append(nb); a["byteOffset"] = 0; a["count"] = len(self.novo[i])
        for i, a in enumerate(js["accessors"]):
            if "_bv" in a: a["bufferView"] = a.pop("_bv")
            elif "bufferView" in a: a["bufferView"] = mapa[a["bufferView"]]
        for im in js.get("images", []):
            if "bufferView" in im: im["bufferView"] = mapa[im["bufferView"]]
        js["bufferViews"] = novos_bv
        while len(out) % 4: out += b"\0"
        js["buffers"][0]["byteLength"] = len(out)
        j = json.dumps(js, separators=(",", ":")).encode()
        while len(j) % 4: j += b" "
        tot = 12 + 8 + len(j) + 8 + len(out)
        open(path, "wb").write(struct.pack("<III", 0x46546C67, 2, tot) + struct.pack("<II", len(j), 0x4E4F534A) + j
                               + struct.pack("<II", len(out), 0x004E4942) + bytes(out))
