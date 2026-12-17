# Rampas do paredão da Laje Nova (08/10/2026, Eduardo #5: "não quero balão aqui, quero rampa pra subir o paredão e conectar a
# rua"). Usado por cidade_viaria.py (exec no mesmo espaço de nomes).
#  • perfil(): a rua local que chega no paredão (Rua_local_4/5/6) vira rampa desde a perimetral até o eixo da Rua_Alta_Norte (cota
#    12,3 m). Sobe com inclinação constante (≈ 11 %) e concordância parabólica nas pontas (máx. ≈ 12,5 %).
#  • muros(): aterro com muro de arrimo dos dois lados (do tampo da calçada até 30 cm abaixo do chão); onde a rampa passa por
#    cima de outra rua (Rua_local_3) vira viaduto: vão aberto, laje com testeira de 0,6 m e encontros (paredes) nas bordas do vão.
import math
import numpy as np
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

INCL_MEDIA = 0.11
PONTA = 0.12          # fração do comprimento da rampa em cada concordância


def _f(u):
    """0→1 com rampa reta no meio e parábolas nas pontas (inclinação máx = média / (1 − PONTA))"""
    e = PONTA
    if u <= 0: return 0.0
    if u >= 1: return 1.0
    if u < e: return u * u / (2 * e * (1 - e))
    if u > 1 - e: return 1 - (1 - u) ** 2 / (2 * e * (1 - e))
    return (u - e / 2) / (1 - e)


def perfil(vias, ln_caixa, z_asf, z_em):
    """Transforma as ruas locais que terminam no paredão em rampas (muda ln, z_pts, zs). Devolve a lista das rampas."""
    rampas = []
    for v in [w for w in vias if w["origem"] == "local"]:
        ln = v["ln"]; cs = list(ln.coords)
        if __import__("os").environ.get("DEPURA"): print("  local", v["nome"], [tuple(round(c, 1) for c in cs[0]), tuple(round(c, 1) for c in cs[-1])], [ (w["nome"], round(w["ln"].distance(Point(cs[-1])),1), round(max(w["zs"]),2)) for w in vias if max(w["zs"]) > 5][:6])
        for k in (0, -1):
            q = Point(cs[k])
            if not ln_caixa.buffer(12.0).contains(q): continue
            altas = [w for w in vias if w is not v and max(w["zs"]) > 10.0 and w["ln"].distance(q) < 30.0]
            if not altas: continue
            w = min(altas, key=lambda w: w["ln"].distance(q))
            seq = cs[::-1] if k == 0 else cs[:]               # seq termina na ponta do paredão
            a = np.array(seq[-1]); b = np.array(seq[-2]); d = (a - b) / np.linalg.norm(a - b)
            raio = LineString([tuple(b), tuple(a + d * 45.0)])
            h = raio.intersection(w["ln"])
            pts = [h] if h.geom_type == "Point" else [g for g in getattr(h, "geoms", []) if g.geom_type == "Point"]
            if not pts: continue
            fim = min(pts, key=lambda g: g.distance(Point(tuple(b))))
            seq[-1] = (fim.x, fim.y)
            L = LineString(seq); zt = z_em(w, (fim.x, fim.y))
            cruz = L.intersection(ln_caixa.exterior)
            cp = [cruz] if cruz.geom_type == "Point" else [g for g in getattr(cruz, "geoms", []) if g.geom_type == "Point"]
            s_borda = min(L.project(g) for g in cp) if cp else L.length - 10.0
            Lr = min((zt - z_asf) / INCL_MEDIA, s_borda - 16.0)          # deixa 16 m planos no pé (cruzamento da perimetral)
            s0 = s_borda - Lr
            n = int(L.length / 2.0) + 1
            P = [L.interpolate(i * L.length / (n - 1)) for i in range(n)]
            Z = [z_asf + (zt - z_asf) * _f((L.project(p) - s0) / Lr) for p in P]
            xy = [(p.x, p.y) for p in P]
            if k == 0: xy, Z = xy[::-1], Z[::-1]
            v["ln"] = LineString(xy); v["z_pts"] = xy; v["zs"] = Z; v["rampa"] = True
            print(f"rampa do paredão: {v['nome']} {L.length:.0f} m, sobe {zt - z_asf:.1f} m em {Lr:.0f} m ({(zt - z_asf) / Lr * 100:.1f} % média)")
            rampas.append(v)
            break
    return rampas


def muros(rampas, deck, vias_baixo, ln_caixa, fz_de, z_chao, z_calc_extra, guia):
    """Malha (v, t) dos muros de arrimo + viadutos. deck[id(v)] = polígono da pista+calçadas da rampa; fz_de(v) = cota do asfalto."""
    V, T = [], []

    def quad(a, b, c, d, nrm):
        i = len(V); V.extend([a, b, c, d])
        n = np.cross(np.subtract(b, a), np.subtract(c, a))
        # pontos em (x, altura, norte); o malha.json é (x, norte, altura): a troca de eixos inverte o produto vetorial
        if np.dot(n, nrm) <= 0: T.extend([(i, i + 1, i + 2), (i, i + 2, i + 3)])
        else: T.extend([(i, i + 2, i + 1), (i, i + 3, i + 2)])

    for v in rampas:
        D = deck[id(v)].difference(ln_caixa.buffer(-0.3))                   # em cima do patamar o bloco já está lá
        fz = fz_de(v)
        vaos = unary_union([w["ln"].buffer(9.0) for w in vias_baixo if w is not v and w["ln"].intersects(v["ln"])])
        for g in (list(D.geoms) if D.geom_type == "MultiPolygon" else [D]):
            if g.is_empty: continue
            anel = list(g.exterior.coords)
            for a, b in zip(anel[:-1], anel[1:]):
                L = math.dist(a, b)
                if L < 1e-3: continue
                k = max(1, int(math.ceil(L / 1.5)))
                for j in range(k):
                    p = np.add(a, np.subtract(b, a) * j / k); q = np.add(a, np.subtract(b, a) * (j + 1) / k); m = (p + q) / 2
                    dd = (q - p) / np.linalg.norm(q - p); nrm2 = np.array([dd[1], -dd[0]])
                    if g.contains(Point(m + nrm2 * 0.2)): nrm2 = -nrm2           # normal para FORA do aterro
                    tp, tq = fz(*p) + z_calc_extra, fz(*q) + z_calc_extra
                    if max(tp, tq) - z_chao(*m) < 0.18: continue                  # no pé a rampa já está no chão
                    n3 = (nrm2[0], 0.0, nrm2[1])
                    if vaos.contains(Point(m)):
                        # viaduto: só a testeira (0,6 m) — a rua de baixo passa
                        quad((p[0], tp, p[1]), (q[0], tq, q[1]), (q[0], tq - guia - 0.6, q[1]), (p[0], tp - guia - 0.6, p[1]), n3)
                    else:
                        zb = min(z_chao(*p), z_chao(*q)) - 0.3
                        quad((p[0], tp, p[1]), (q[0], tq, q[1]), (q[0], zb, q[1]), (p[0], zb, p[1]), n3)
        # laje do viaduto (por baixo) e encontros (paredes que fecham o aterro nas bordas do vão)
        for vao in (list(vaos.geoms) if vaos.geom_type == "MultiPolygon" else [vaos]):
            laje = D.intersection(vao)
            for g in (list(laje.geoms) if laje.geom_type == "MultiPolygon" else [laje]):
                if g.is_empty or g.geom_type != "Polygon": continue
                import mapbox_earcut as earcut
                ext = np.array(g.exterior.coords[:-1]); tt = earcut.triangulate_float64(ext, np.array([len(ext)], np.uint32)).reshape(-1, 3)
                for i0, i1, i2 in tt:
                    tri = [(ext[i][0], fz(*ext[i]) - guia - 0.6 + z_calc_extra, ext[i][1]) for i in (i0, i1, i2)]
                    i = len(V); V.extend(tri)
                    n = np.cross(np.subtract(tri[1], tri[0]), np.subtract(tri[2], tri[0]))
                    T.append((i, i + 1, i + 2) if n[1] > 0 else (i, i + 2, i + 1))      # virada para baixo (eixos trocados: sinal invertido)
            borda = vao.boundary.intersection(D)
            for seg in (list(borda.geoms) if hasattr(borda, "geoms") else [borda]):
                if seg.geom_type != "LineString": continue
                c = list(seg.coords)
                for a, b in zip(c[:-1], c[1:]):
                    m = np.add(a, b) / 2; dd = np.subtract(b, a); L = np.linalg.norm(dd)
                    if L < 1e-3: continue
                    dd /= L; nrm2 = np.array([dd[1], -dd[0]])
                    if not vao.contains(Point(m + nrm2 * 0.3)): nrm2 = -nrm2         # encontro olha para dentro do vão
                    ta, tb = fz(*a) + z_calc_extra - guia - 0.6, fz(*b) + z_calc_extra - guia - 0.6
                    za, zb = z_chao(*a) - 0.3, z_chao(*b) - 0.3
                    quad((a[0], ta, a[1]), (b[0], tb, b[1]), (b[0], zb, b[1]), (a[0], za, a[1]), (nrm2[0], 0.0, nrm2[1]))
    return {"v": [[float(x), float(z), float(y)] for x, y, z in V], "t": [list(map(int, t)) for t in T]}
