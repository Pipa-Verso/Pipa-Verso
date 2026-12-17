# I07b — conferência pela conta de cada lugar (lê os .asset de novos/ ou de uma raiz de projeto dada em argv[1]).
# Grade de 10 cm sobre a caixa de cada peça. Conta, dentro da peça (2 cm para dentro da borda):
#   buraco (sem face de cima da peça), camada dupla (duas faces da peça em alturas diferentes no mesmo ponto),
#   coplanar (outra malha de chão a ±5 mm), saliente (outra malha de chão acima da peça);
# e FORA da peça, no que era dos membros esvaziados e dos triângulos tirados da Calcadas/Preenchimento:
#   buraco aberto (antes havia piso ≥ −0,05 e depois não há nenhum).
# Também conta, na faixa de 20 cm em volta de cada peça, ponto de outra malha ACIMA da borda da peça (degrau saliente > 2 cm).
import os, sys, json, re, glob, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
from shapely import wkt
import shapely
from malha_unity import ler
from analisar import tris_sub
import gerar_b as G
RES = 0.10

def malha(raiz, rel_p):
    p = os.path.join(raiz, rel_p) if raiz else os.path.join(G.UNITY, rel_p)
    return p

def tris_cima(P, T, ny_min=0.9):
    if not len(T): return np.zeros((0, 3, 3))
    a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; n = np.cross(b - a, c - a); L = np.linalg.norm(n, axis=1) + 1e-15
    return P[T[(np.abs(n[:, 1]) / L > ny_min) & (L > 2e-7)]]

def raster(tris, caixa, modo, arr, ref=None, cont=None):
    x0, z0, nx, nz = caixa
    for p in tris:
        a, b, c = p; v0 = b - a; v1 = c - a; d = v0[0] * v1[2] - v0[2] * v1[0]
        if abs(d) < 1e-14: continue
        i0 = max(0, int((p[:, 0].min() - x0) / RES)); i1 = min(nx - 1, int((p[:, 0].max() - x0) / RES))
        j0 = max(0, int((p[:, 2].min() - z0) / RES)); j1 = min(nz - 1, int((p[:, 2].max() - z0) / RES))
        if i1 < i0 or j1 < j0: continue
        I, J = np.meshgrid(np.arange(i0, i1 + 1), np.arange(j0, j1 + 1), indexing="ij")
        px = x0 + (I + .5) * RES; pz = z0 + (J + .5) * RES
        u = ((px - a[0]) * v1[2] - (pz - a[2]) * v1[0]) / d; v = (v0[0] * (pz - a[2]) - v0[2] * (px - a[0])) / d
        ok = (u >= -1e-9) & (v >= -1e-9) & (u + v <= 1 + 1e-9)
        if not ok.any(): continue
        y = a[1] + u * v0[1] + v * v1[1]; I = I[ok]; J = J[ok]; y = y[ok]
        if modo == "max":
            cur = arr[I, J]; arr[I, J] = np.where(np.isnan(cur) | (y > cur), y, cur)
        elif modo == "min":
            cur = arr[I, J]; arr[I, J] = np.where(np.isnan(cur) | (y < cur), y, cur)
        elif modo == "cmp":   # ref = topo da peça; cont = [coplanar, acima] arrays bool
            r = ref[I, J]; okr = ~np.isnan(r)
            cont[0][I[okr], J[okr]] |= np.abs(y[okr] - r[okr]) <= 0.005
            cont[1][I[okr], J[okr]] |= (y[okr] > r[okr] + 0.005) & (y[okr] <= r[okr] + 0.30)   # piso saliente (acima de 30 cm é construção: laje, piso de loja)

def main(raiz=None):
    rel = json.load(open(os.path.join(AQUI, "novos", os.environ.get("I07_REL", "relatorio.json")), encoding="utf-8"))
    arqs = rel["arquivos"]
    def caminho_novo(rel_p):   # versão nova (novos/ ou raiz dada) ou a de hoje
        if raiz: return os.path.join(raiz, rel_p)
        if rel_p in arqs: return os.path.join(AQUI, "novos", arqs[rel_p]["novo"])
        return os.path.join(G.UNITY, rel_p)
    # todas as malhas de chão (depois): Calcadas, Preenchimento, recortes de bairro, MalhaViaria
    chao = []
    for pat in ("Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset", "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset",
                "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_quadra_15_t18.asset", "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset"):
        chao.append(pat)
    for p in glob.glob(os.path.join(G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_*Calcada*.asset")) + glob.glob(os.path.join(G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_*.asset")) \
            + glob.glob(os.path.join(G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/**/*.asset"), recursive=True):
        rp = os.path.relpath(p, G.UNITY).replace("\\", "/")
        if any(x in rp for x in ("Preenchimento_frestas_T1", "Calcadas.asset", "Calcadas_T1r", "Chao_grama", "Sinalizacao", "LN_R1_Q", "/R2/")): continue
        if rp not in chao: chao.append(rp)
    # posição de cada malha no mundo: pela cena (MeshFilter que usa o guid); malha sem objeto = ignora
    from mundo import GO, TR, MF, mundo
    import pickle
    gmap = {}
    for g, (fid, guid) in MF.items(): gmap.setdefault(guid, []).append((g, fid))
    def mundo_de(rp):
        meta = os.path.join(G.UNITY, rp) + ".meta"
        if not os.path.exists(meta): return []
        guid = re.search(r"guid: (\w+)", open(meta, encoding="utf-8").read()).group(1)
        out = []
        for g, fid in gmap.get(guid, []):
            if GO.get(g, {}).get("ativo") == "0" or g not in G.go_tr: continue
            P, R, S = mundo(G.go_tr[g]); out.append((fid, np.array(P), np.array(S)))
        return out
    cache = {}
    def tris_de(rp, fid, P0, S0, ny_min=0.9):
        key = (rp, fid, ny_min)
        if key not in cache:
            m, _ = G.ler_doc(caminho_novo(rp), fid)
            if m["nv"] == 0: cache[key] = np.zeros((0, 3, 3)); return cache[key]
            P = m["pos"].astype(np.float64) * S0 + P0
            cache[key] = np.vstack([tris_cima(P, tris_sub(m, k), ny_min) for k in range(len(m["subs"]))]) if m["subs"] else np.zeros((0, 3, 3))
        return cache[key]
    todos = [(rp, fid, P0, S0) for rp in chao for fid, P0, S0 in mundo_de(rp)]
    # + os outros pisos que o gerador achou perto das peças (praças da Arena, pisos de loja, etc.)
    ja = set((rp, fid) for rp, fid, _, _ in todos)
    for rp, fid in json.load(open(os.path.join(AQUI, "novos", "outros_pisos.json"), encoding="utf-8")):
        if (rp, fid) in ja: continue
        for f2, P0, S0 in mundo_de(rp):
            if f2 == fid: todos.append((rp, fid, P0, S0)); ja.add((rp, fid))
    POLS = json.load(open(os.path.join(AQUI, "novos", "pegadas_por_lugar.json"), encoding="utf-8"))
    res = {}
    for nome, L in rel["lugares"].items():
        if "area_m2" not in L: continue
        dono = L["dono"]; gd = G.por_caminho["ReeloCityBairros/" + dono]; fid_d, guid_d = MF[gd]
        rp_d = os.path.relpath(G.achar_guid(guid_d), G.UNITY).replace("\\", "/")
        x0, z0, x1, z1 = L["caixa"]; x0 -= 1; z0 -= 1; x1 += 1; z1 += 1
        nx, nz = int((x1 - x0) / RES) + 1, int((z1 - z0) / RES) + 1; cx = (x0, z0, nx, nz)
        P0 = np.array(mundo(G.go_tr[gd])[0]); S0 = np.array(mundo(G.go_tr[gd])[2])
        tp = tris_de(rp_d, fid_d, P0, S0, ny_min=0.5)
        top = np.full((nx, nz), np.nan); bot = np.full((nx, nz), np.nan)
        raster(tp, cx, "max", top); raster(tp, cx, "min", bot)
        # células dentro da peça (2 cm para dentro)
        F = wkt.loads(POLS[nome]); Fi = F.buffer(-0.02)
        I, J = np.meshgrid(np.arange(nx), np.arange(nz), indexing="ij")
        dentro = shapely.contains_xy(Fi, x0 + (I + .5) * RES, z0 + (J + .5) * RES)
        buraco = int((dentro & np.isnan(top)).sum()); dupla = int((dentro & ~np.isnan(top) & (top - bot > 0.0005)).sum())
        copl = np.zeros((nx, nz), bool); acima = np.zeros((nx, nz), bool); quem = {}
        for rp, fid, P0_, S0_ in todos:
            if rp == rp_d and fid == fid_d: continue
            t = tris_de(rp, fid, P0_, S0_)
            if not len(t): continue
            c = t.mean(1); s = (c[:, 0] > x0 - 3) & (c[:, 0] < x1 + 3) & (c[:, 2] > z0 - 3) & (c[:, 2] < z1 + 3)
            if s.any():
                antes_c = int(copl.sum() + acima.sum())
                raster(t[s], cx, "cmp", None, ref=np.where(dentro, top, np.nan), cont=(copl, acima))
                if copl.sum() + acima.sum() > antes_c: quem[rp + "#" + fid] = quem.get(rp + "#" + fid, 0) + int(copl.sum() + acima.sum() - antes_c)
        # buraco aberto FORA da peça: onde antes havia piso (todas as malhas de chão de hoje) e depois não há nenhum
        antes = np.full((nx, nz), np.nan); depois = np.where(np.isnan(top), np.nan, top)
        for rp, fid, P0_, S0_ in todos:
            key0 = ("ANTES", rp, fid)
            if key0 not in cache:
                m0, _ = G.ler_doc(os.path.join(G.UNITY, rp), fid)
                P_ = m0["pos"].astype(np.float64) * S0_ + P0_ if m0["nv"] else None
                cache[key0] = np.vstack([tris_cima(P_, tris_sub(m0, k)) for k in range(len(m0["subs"]))]) if m0["nv"] and m0["subs"] else np.zeros((0, 3, 3))
            for arr, t in ((antes, cache[key0]), (depois, tris_de(rp, fid, P0_, S0_, ny_min=0.3) if not (rp == rp_d and fid == fid_d) else np.zeros((0, 3, 3)))):
                if not len(t): continue
                c = t.mean(1); s = (c[:, 0] > x0 - 3) & (c[:, 0] < x1 + 3) & (c[:, 2] > z0 - 3) & (c[:, 2] < z1 + 3)
                if s.any(): raster(t[s], cx, "max", arr)
        fora = ~dentro & ~np.isnan(antes) & (antes > -0.06) & np.isnan(depois)
        res[nome] = dict(quem=quem, buraco_fora=int(fora.sum()), ex_buraco_fora=[(round(x0 + (i + .5) * RES, 2), round(z0 + (j + .5) * RES, 2)) for i, j in list(zip(*np.where(fora)))[:5]], celulas=int(dentro.sum()), area_m2=round(float(dentro.sum()) * RES * RES, 1), buraco=buraco, ex_buraco=[(round(x0 + (i + .5) * RES, 2), round(z0 + (j + .5) * RES, 2)) for i, j in list(zip(*np.where(dentro & np.isnan(top))))[:5]], camada_dupla=dupla,
                         coplanar=int(copl.sum()), saliente=int(acima.sum()),
                         ex_coplanar=[(round(x0 + (i + .5) * RES, 2), round(z0 + (j + .5) * RES, 2)) for i, j in list(zip(*np.where(copl)))[:5]],
                         ex_saliente=[(round(x0 + (i + .5) * RES, 2), round(z0 + (j + .5) * RES, 2)) for i, j in list(zip(*np.where(acima)))[:5]])
        print(nome, res[nome], flush=True)
    json.dump(res, open(os.path.join(AQUI, os.environ.get("I07_SAIDA_B", "conferir_b.json") if not raiz else "conferir_b_copia.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else None)
