# Passo 3/5: acha TODAS as faces coplanares sobrepostas (voltadas para cima, normal.y > 0,9; mesmo plano: normal +-0,02 e
# distancia < 12 mm; area sobreposta >= 1 cm2, o T03 usava 100 cm2) nos objetos do escopo (objetos.json), no espaco do mundo.
# Uso: python deteccao.py base|final   (base = depois do T03; final = depois deste aplicador). Grava pares_<modo>.json.
import os, sys, json, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "t03_faces_predios"))
import sobrepos, glb, malha
PROJ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
AREA_MIN = 1e-4

def raiz_de(modo, arq):
    for r in ([os.path.join(AQUI, "final", "Assets")] if modo == "final" else []) + [os.path.join(AQUI, "base", "Assets"), PROJ]:
        if os.path.exists(os.path.join(r, arq)): return r

class Leitor:
    def __init__(self, modo): self.modo = modo; self.txt = {}; self.glbc = {}
    def asset(self, arq, fid):
        if arq not in self.txt:
            t = open(os.path.join(raiz_de(self.modo, arq), arq), encoding="utf-8", newline="").read()
            self.txt[arq] = (t, malha.indice_docs(t))
        t, docs = self.txt[arq]; f = malha.achar_doc(docs, fid)
        if f is None: return None
        m = malha.Malha(t[docs[f][0]:docs[f][1]]); p = m.pos()
        return m.nome, [p[m.tris(s)] if len(m.tris(s)) else np.zeros((0, 3, 3)) for s in range(len(m.subs))]
    def glb(self, arq, no):
        if arq not in self.glbc:
            self.glbc[arq] = {}
            for p in glb.triangulos(os.path.join(raiz_de(self.modo, arq), arq)): self.glbc[arq].setdefault(p["no"], []).append(p["local"])
        s = self.glbc[arq].get(no)
        return (no, s) if s is not None else None

def faces_cima(objs, modo):
    L = Leitor(modo); T, D, SUB, LOC = [], [], [], []
    for k, o in enumerate(objs):
        r = L.asset(o["arquivo"], o["fid"]) if o["arquivo"].endswith(".asset") else L.glb(o["arquivo"], o["caminho"].rsplit("/", 1)[1])
        if r is None: continue
        M = np.array(o["M"]); det = np.linalg.det(M[:3, :3])
        for si, t in enumerate(r[1]):
            if not len(t): continue
            w = (np.c_[t.reshape(-1, 3), np.ones(t.size // 3)] @ M.T)[:, :3].reshape(-1, 3, 3)
            if det < 0: w = w[:, ::-1]
            n = np.cross(w[:, 1] - w[:, 0], w[:, 2] - w[:, 0]); a = np.linalg.norm(n, axis=1)
            ok = np.where((a > 2e-10) & (n[:, 1] > 0.9 * np.maximum(a, 1e-12)))[0]   # toda face (o T03 pulava < 1 cm2)
            if not len(ok): continue
            T.append(w[ok]); D.append(np.full(len(ok), k)); SUB.append(np.full(len(ok), si)); LOC.append(ok)
    return np.concatenate(T), np.concatenate(D), np.concatenate(SUB), np.concatenate(LOC)

if __name__ == "__main__":
    modo = sys.argv[1]; AREA_MIN = float(sys.argv[2]) if len(sys.argv) > 2 else AREA_MIN
    objs = json.load(open(os.path.join(AQUI, "objetos.json"), encoding="utf-8"))["objetos"]
    T, D, SUB, LOC = faces_cima(objs, modo)
    print(modo, "faces para cima:", len(T), flush=True)
    pares, nn, ar = sobrepos.achar(T, D, area_min=AREA_MIN, face_min=1e-10 if AREA_MIN < 1e-4 else 1e-4)
    out = [dict(a=int(D[i]), sa=int(SUB[i]), ta=int(LOC[i]), b=int(D[j]), sb=int(SUB[j]), tb=int(LOC[j]), area=round(x, 6),
                y=round(float(T[i][:, 1].mean()), 3)) for i, j, x in pares]
    json.dump(out, open(os.path.join(AQUI, f"pares_{modo}" + (sys.argv[3] if len(sys.argv) > 3 else "") + ".json"), "w"), indent=0)
    print("pares:", len(out), "area somada:", round(sum(p["area"] for p in out), 3), "m2")
