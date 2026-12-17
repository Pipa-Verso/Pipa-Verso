# I07b — Preenchimento_frestas (remendo) contra o piso visível, no mapa inteiro, ANTES (hoje) e DEPOIS (novos/):
# células de 0,25 m cobertas por face de cima do remendo; conta as que ficam coplanares (±5 mm) ou salientes (5 mm a 12 cm)
# sobre um piso (Calcadas, peças, lotes, praças, canteiros, recortes de bairro), em quadrados de 20 m.
import os, sys, json, glob, re, numpy as np, collections
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
import gerar_b as G
from analisar import tris_sub
from mundo import MF, mundo
RES = 0.25
rel = json.load(open(os.path.join(AQUI, "novos", os.environ.get("I07_REL", "relatorio.json")), encoding="utf-8")); arqs = rel["arquivos"]
gmap = {}
for g, (fid, guid) in MF.items(): gmap.setdefault(guid, []).append((g, fid))

def cima(P, T):
    if not len(T): return np.zeros((0, 3, 3))
    a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; n = np.cross(b - a, c - a); L = np.linalg.norm(n, axis=1) + 1e-15
    return P[T[(np.abs(n[:, 1]) / L > 0.9) & (L > 2e-7)]]

def raster(tris, H, modo):
    for p in tris:
        a, b, c = p; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
        if abs(d) < 1e-14: continue
        I, J = np.meshgrid(np.arange(int(np.floor(p[:, 0].min() / RES)), int(np.floor(p[:, 0].max() / RES)) + 1),
                           np.arange(int(np.floor(p[:, 2].min() / RES)), int(np.floor(p[:, 2].max() / RES)) + 1), indexing="ij")
        px = (I + .5) * RES; pz = (J + .5) * RES
        u = ((px - a[0]) * v1[2] - (pz - a[2]) * v1[0]) / d; v = (v0[0] * (pz - a[2]) - v0[2] * (px - a[0])) / d
        ok = (u >= -1e-9) & (v >= -1e-9) & (u + v <= 1 + 1e-9)
        y = a[1] + u * v0[1] + v * v1[1]
        for i, j, yy in zip(I[ok], J[ok], y[ok]):
            k = (int(i), int(j))
            if modo == "pre":
                if k not in H or yy > H[k]: H[k] = float(yy)
            elif k in H: modo.append((k, float(yy)))

def estado(novo):
    def cam(rp): return os.path.join(AQUI, "novos", arqs[rp]["novo"]) if (novo and rp in arqs) else os.path.join(G.UNITY, rp)
    pre_rp = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset"
    m = G.ler(cam(pre_rp)); P = m["pos"].astype(np.float64)
    H = {}
    raster(np.vstack([cima(P, tris_sub(m, k)) for k in range(len(m["subs"])) if len(tris_sub(m, k))]), H, "pre")
    hits = []
    pats = ["Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset", "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_quadra_15_t18.asset",
            "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset"]
    pats += [os.path.relpath(p, G.UNITY).replace("\\", "/") for p in glob.glob(os.path.join(G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_*.asset"))]
    pats += [os.path.relpath(p, G.UNITY).replace("\\", "/") for p in glob.glob(os.path.join(G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/**/*.asset"), recursive=True)
             if not any(x in p for x in ("Preenchimento_frestas", "Calcadas", "Chao_grama", "Sinalizacao", "LN_R1_Q", "Asfalto"))]
    for rp in pats:
        meta = os.path.join(G.UNITY, rp) + ".meta"
        if not os.path.exists(meta): continue
        guid = re.search(r"guid: (\w+)", open(meta, encoding="utf-8").read(300)).group(1)
        for g, fid in gmap.get(guid, []):
            if g not in G.go_tr or G.GO.get(g, {}).get("ativo") == "0": continue
            P0, R, S0 = mundo(G.go_tr[g])
            try: mm, _ = G.ler_doc(cam(rp), fid)
            except Exception: continue
            if mm["nv"] == 0 or not mm["subs"]: continue
            Pm = mm["pos"].astype(np.float64) * np.array(S0) + np.array(P0)
            for k in range(len(mm["subs"])):
                t = cima(Pm, tris_sub(mm, k))
                if len(t): raster(t, H, hits)
    copl = collections.Counter(); sal = collections.Counter()
    melhor = {}
    for k, y in hits:
        d = H[k] - y
        if k not in melhor or y > melhor[k]: melhor[k] = y
    for k, y in melhor.items():
        d = H[k] - y; q = (int(k[0] * RES // 20) * 20, int(k[1] * RES // 20) * 20)
        if abs(d) <= 0.005: copl[q] += 1
        elif 0.005 < d <= 0.12: sal[q] += 1
    return copl, sal

if __name__ == "__main__":
    out = {}
    for nome, novo in (("antes", False), ("depois", True)):
        c, s = estado(novo)
        out[nome] = dict(coplanar_m2=round(sum(c.values()) * RES * RES, 2), saliente_m2=round(sum(s.values()) * RES * RES, 2),
                         por_20m={"x%d z%d" % k: [round(c.get(k, 0) * RES * RES, 2), round(s.get(k, 0) * RES * RES, 2)] for k in sorted(set(c) | set(s))})
        print(nome, out[nome]["coplanar_m2"], out[nome]["saliente_m2"], flush=True)
    json.dump(out, open(os.path.join(AQUI, os.environ.get("I07_SAIDA_R", "conferir_remendo.json")), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
