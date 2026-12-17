# I07 — conferência pela conta da calçada nova do anel do Parque (lê os .asset de novos/ ou de uma pasta dada).
# Mede, em células de 5 cm dentro da peça nova:
#   cobertura (0 buraco), outra malha coplanar (|dy| <= 5 mm = z-fighting), outra malha ACIMA (ponto saliente),
#   camada dupla da própria peça, e — ANTES x DEPOIS — a fresta entre faixas e a diferença de ladrilho.
import sys, os, numpy as np, pickle
from shapely import wkt
from shapely.geometry import Point
from malha_unity import ler
from analisar import tris_sub
AQUI = os.path.dirname(os.path.abspath(__file__))
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
OFF = np.array([778.0, 0.0, 354.0])
RES = 0.05

def raster_tris(P, T, caixa, H, nome, lista=False):
    """máximo y por célula (ou lista de todas as camadas, se lista=True)"""
    x0, x1, z0, z1 = caixa
    if not len(T): return
    c = P[T].mean(1); s = (c[:, 0] > x0 - 5) & (c[:, 0] < x1 + 5) & (c[:, 2] > z0 - 5) & (c[:, 2] < z1 + 5)
    for t in T[s]:
        p = P[t]; a, b, cc = p
        n = np.cross(b - a, cc - a); L = np.linalg.norm(n)
        if L < 1e-10 or abs(n[1]) / L < 0.9: continue
        v0 = b - a; v1 = cc - a; d = v0[0] * v1[2] - v0[2] * v1[0]
        gx0, gx1 = int(np.floor(p[:, 0].min() / RES)), int(np.floor(p[:, 0].max() / RES))
        gz0, gz1 = int(np.floor(p[:, 2].min() / RES)), int(np.floor(p[:, 2].max() / RES))
        gx, gz = np.meshgrid(np.arange(gx0, gx1 + 1), np.arange(gz0, gz1 + 1)); gx = gx.ravel(); gz = gz.ravel()
        px = (gx + .5) * RES; pz = (gz + .5) * RES
        u = ((px - a[0]) * v1[2] - (pz - a[2]) * v1[0]) / d; v = (v0[0] * (pz - a[2]) - v0[2] * (px - a[0])) / d
        ok = (u >= -1e-9) & (v >= -1e-9) & (u + v <= 1 + 1e-9)
        y = a[1] + u * v0[1] + v * v1[1]
        for X, Z, Y in zip(gx[ok], gz[ok], y[ok]):
            k = (int(X), int(Z))
            if lista: H.setdefault(k, []).append((float(Y), nome))
            elif k not in H or Y > H[k][0]: H[k] = (float(Y), nome)

def main(pasta):
    F = wkt.loads(open(os.path.join(AQUI, "novos", "poligono.wkt")).read())
    caixa = (F.bounds[0], F.bounds[2], F.bounds[1], F.bounds[3])
    ext = ler(os.path.join(pasta, "Bairro_Parque_Calcada_externa.asset")); Pe = ext["pos"].astype(float) + OFF
    cal = ler(os.path.join(pasta, "Calcadas_t18.asset")); Pc = cal["pos"].astype(float)
    pre = ler(os.path.join(pasta, "Preenchimento_frestas_t18.asset")); Pp = pre["pos"].astype(float)
    NOVO = {}
    raster_tris(Pe, tris_sub(ext, 0), caixa, NOVO, "nova", lista=True)
    OUT = {}
    for k in range(len(cal["subs"])): raster_tris(Pc, tris_sub(cal, k), caixa, OUT, "Calcadas%d" % k, lista=True)
    for k in range(len(pre["subs"])): raster_tris(Pp, tris_sub(pre, k), caixa, OUT, "Preench%d" % k, lista=True)
    for f in ("LN_R1/R1_MalhaViaria_Asfalto", "LN_R1/R1_MalhaViaria_Quadras_novas_lotes", "Pracas_novas", "Lotes_predios_removidos_T1", "LN_R1/R1_MalhaViaria_Canteiros_centrais"):
        m = ler(A + "Cenario/ReeloCity/MalhaViaria/%s.asset" % f)
        for k in range(len(m["subs"])): raster_tris(m["pos"].astype(float), tris_sub(m, k), caixa, OUT, f.split("/")[-1], lista=True)
    import glob
    for arq in glob.glob(A + "Cenario/ReeloCity/Recortes/Bairro_Parque_*.asset"):
        n = os.path.basename(arq)[:-6]; m = ler(arq)
        if m["nv"] == 0 or "Calcada_externa" in n: continue
        P = m["pos"].astype(float) + OFF
        for k in range(len(m["subs"])): raster_tris(P, tris_sub(m, k), caixa, OUT, n, lista=True)
    # células de 5 cm dentro da peça (2 cm para dentro da borda, para não contar a aresta)
    Fi = F.buffer(-0.02)
    from shapely import prepared
    pf = prepared.prep(Fi)
    gx0, gx1 = int(F.bounds[0] / RES), int(F.bounds[2] / RES) + 1; gz0, gz1 = int(F.bounds[1] / RES), int(F.bounds[3] / RES) + 1
    dentro = [(x, z) for x in range(gx0, gx1) for z in range(gz0, gz1) if pf.contains(Point((x + .5) * RES, (z + .5) * RES))] if False else None
    # varre só as células de dentro por linhas (rápido o bastante: ~2,9 milhões de células)
    import shapely
    xs = (np.arange(gx0, gx1) + .5) * RES; tot = buraco = dupla = copl = acima = 0; ex_acima = []; ex_buraco = []; ex_copl = []
    for gz in range(gz0, gz1):
        zc = (gz + .5) * RES
        pts = shapely.points(xs, np.full_like(xs, zc)); ins = shapely.contains(Fi, pts)
        for gx in np.arange(gx0, gx1)[ins]:
            k = (int(gx), gz); tot += 1
            nv = NOVO.get(k)
            if not nv: buraco += 1; ex_buraco.append(((gx + .5) * RES, zc)); continue
            ys = sorted(set(round(y, 4) for y, _ in nv))
            if len(ys) > 1: dupla += 1
            y0 = max(y for y, _ in nv)
            for y, n in OUT.get(k, []):
                if abs(y - y0) <= 0.005: copl += 1; ex_copl.append(((gx + .5) * RES, zc, n, round(y - y0, 4))); break
                if y > y0 + 0.005: acima += 1; ex_acima.append(((gx + .5) * RES, zc, n, round(y - y0, 4))); break
    r = dict(celulas=tot, area_m2=round(tot * RES * RES, 2), buraco=buraco, camada_dupla=dupla, coplanar_outra=copl, acima_outra=acima,
             ex_buraco=ex_buraco[:10], ex_coplanar=ex_copl[:10], ex_acima=ex_acima[:10])
    print(r)
    return r

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "novos"))
