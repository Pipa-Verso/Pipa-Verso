"""Ajusta a espessura dos membros do corpo base a do Hunyuan, por segmento de osso.

Para cada osso, mede o raio mediano em volta do eixo (corpo e Hunyuan, so na
pele do Hunyuan) e escala radialmente os vertices do corpo, ponderado pelo peso
de skin daquele osso. Mudanca de baixa frequencia: nao amassa detalhes.
"""
import bpy
import numpy as np
from segmentar import PECAS

DEPURAR = False
SEGMENTOS = ['upperarm_l', 'lowerarm_l', 'upperarm_r', 'lowerarm_r',
             'thigh_l', 'calf_l', 'thigh_r', 'calf_r']


def _raio(pts, a, b):
    ab = b - a
    t = ((pts - a) @ ab) / (ab @ ab)
    dentro = (t > 0.15) & (t < 0.85)
    proj = a + np.outer(t, ab)
    r = np.linalg.norm(pts - proj, axis=1)
    return r, t, dentro


def raio_por_fatias(pts, a, b, r_max, n=8):
    """Raio medio em fatias ao longo do segmento, cada fatia em torno do seu
    proprio centroide (o membro do Hunyuan nao fica exatamente no eixo)."""
    ab = b - a
    L2 = ab @ ab
    t = ((pts - a) @ ab) / L2
    eixo = ab / np.sqrt(L2)
    raios = []
    for k in range(n):
        t0, t1 = 0.15 + 0.7 * k / n, 0.15 + 0.7 * (k + 1) / n
        sl = pts[(t > t0) & (t < t1)]
        if len(sl) < 8:
            continue
        c = a + ab * (t0 + t1) / 2
        rad = sl - c - np.outer((sl - c) @ eixo, eixo)
        perto = np.linalg.norm(rad, axis=1) < r_max
        if perto.sum() < 8:
            continue
        cen = rad[perto].mean(0)
        raios.append(np.median(np.linalg.norm(rad[perto] - cen, axis=1)))
    return float(np.median(raios)) if raios else None


def triangulos(obj, faces_ok=None):
    me = obj.data
    me.calc_loop_triangles()
    mw = np.array(obj.matrix_world)
    co = np.array([v.co[:] for v in me.vertices]) @ mw[:3, :3].T + mw[:3, 3]
    tri = np.array([t.vertices[:] for t in me.loop_triangles])
    if faces_ok is not None:
        pol = np.array([t.polygon_index for t in me.loop_triangles])
        tri = tri[faces_ok[pol]]
    return co[tri]  # (n, 3, 3)


def perimetro(tris, ponto, eixo, r_max):
    """Perimetro do corte das faces pelo plano (ponto, eixo), so perto do eixo."""
    d = (tris - ponto) @ eixo                          # (n, 3)
    cruza = (d.min(1) < 0) & (d.max(1) > 0)
    T, D = tris[cruza], d[cruza]
    segs = []
    for (p0, p1, p2), (d0, d1, d2) in zip(T, D):
        pts = []
        for (pa, da), (pb, db) in (((p0, d0), (p1, d1)), ((p1, d1), (p2, d2)), ((p2, d2), (p0, d0))):
            if (da < 0) != (db < 0):
                pts.append(pa + (pb - pa) * (da / (da - db)))
        if len(pts) == 2:
            segs.append(pts)
    if not segs:
        return 0.0
    S = np.array(segs)
    meio = S.mean(1) - ponto
    meio -= np.outer(meio @ eixo, eixo)
    perto = np.linalg.norm(meio, axis=1) < r_max
    return float(np.linalg.norm(S[perto, 1] - S[perto, 0], axis=1).sum())


def secao(pts, ponto, eixo, espessura, r_max):
    """Largura + profundidade (p5..p95) da fatia de pontos em volta do eixo."""
    d = (pts - ponto) @ eixo
    sl = pts[np.abs(d) < espessura]
    if len(sl) < 12:
        return None
    rad = sl - ponto - np.outer((sl - ponto) @ eixo, eixo)
    cen = np.median(rad, 0)
    rad = rad[np.linalg.norm(rad - cen, axis=1) < r_max]
    if len(rad) < 12:
        return None
    u = np.cross(eixo, [0, 0, 1.0] if abs(eixo[2]) < 0.9 else [1.0, 0, 0]); u /= np.linalg.norm(u)
    v = np.cross(eixo, u)
    eu, ev = rad @ u, rad @ v
    return (np.percentile(eu, 95) - np.percentile(eu, 5)) + (np.percentile(ev, 95) - np.percentile(ev, 5))


def extensao_fatia(P, eixo_fatia, valor, lado_eixo, lado_sinal, esp=0.015):
    """Soma das extensoes (p3..p97) nos dois eixos perpendiculares, numa fatia
    alinhada ao eixo do mundo, so do lado indicado (perna/braco esquerdo ou direito)."""
    s = P[(np.abs(P[:, eixo_fatia] - valor) < esp) & (P[:, lado_eixo] * lado_sinal > 0.02)]
    if len(s) < 10:
        return None
    outros = [k for k in range(3) if k != eixo_fatia]
    return sum(np.percentile(s[:, k], 97) - np.percentile(s[:, k], 3) for k in outros)


def extensao_corte(tris, eixo_fatia, valor, lado_sinal):
    """Corta as faces pelo plano eixo=valor e mede a extensao do contorno nos
    outros dois eixos, so do lado indicado (x>0 esquerdo, x<0 direito)."""
    n = np.zeros(3); n[eixo_fatia] = 1.0
    d = tris[:, :, eixo_fatia] - valor
    cruza = (d.min(1) < 0) & (d.max(1) > 0)
    pts = []
    for P, D in zip(tris[cruza], d[cruza]):
        for i, k in ((0, 1), (1, 2), (2, 0)):
            if (D[i] < 0) != (D[k] < 0):
                pts.append(P[i] + (P[k] - P[i]) * (D[i] / (D[i] - D[k])))
    if len(pts) < 6:
        return None
    pts = np.array(pts)
    pts = pts[pts[:, 0] * lado_sinal > 0.02]
    if len(pts) < 6:
        return None
    outros = [k for k in range(3) if k != eixo_fatia]
    return sum(np.ptp(pts[:, k]) for k in outros)


def ajustar(corpo, hy, rig, limites=(0.5, 1.8)):
    mw = np.array(corpo.matrix_world)
    co = np.array([v.co[:] for v in corpo.data.vertices]) @ mw[:3, :3].T + mw[:3, 3]
    hco = np.array([v.co[:] for v in hy.data.vertices]) @ np.array(hy.matrix_world)[:3, :3].T + np.array(hy.matrix_world)[:3, 3]
    # vertices do Hunyuan que pertencem a faces de pele
    lab = np.empty(len(hy.data.polygons), dtype=np.int32)
    hy.data.attributes['peca'].data.foreach_get('value', lab)
    pele_v = set()
    for p in hy.data.polygons:
        if lab[p.index] == PECAS.index('pele'):
            pele_v.update(p.vertices)
    hpele = hco[sorted(pele_v)]
    gb = corpo.vertex_groups['body'].index
    no_corpo = np.array([any(x.group == gb for x in v.groups) for v in corpo.data.vertices])
    pol_ok = np.array([all(no_corpo[list(p.vertices)]) for p in corpo.data.polygons])
    tris_corpo = triangulos(corpo, pol_ok)  # sem as malhas auxiliares ocultas do MPFB
    tris_hy = triangulos(hy)
    tris_pele = triangulos(hy, lab == PECAS.index('pele'))
    rmw = rig.matrix_world
    deslocar = np.zeros_like(co)
    relatorio = {}
    for nome in SEGMENTOS:
        b = rig.data.bones[nome]
        a = np.array(rmw @ b.head_local); c = np.array(rmw @ b.tail_local)
        g = corpo.vertex_groups.get(nome)
        if g is None:
            continue
        w = np.zeros(len(co))
        for v in corpo.data.vertices:
            for x in v.groups:
                if x.group == g.index:
                    w[v.index] = x.weight
        sel = (w > 0.5) & no_corpo  # sem as malhas auxiliares ocultas
        eixo = (c - a) / np.linalg.norm(c - a)
        razoes = []
        perna = nome.startswith(('thigh', 'calf'))
        eixo_fatia = 2 if perna else 0           # pernas: fatias em z; bracos (T-pose): em x
        sinal = 1 if nome.endswith('_l') else -1
        for t in (0.3, 0.45, 0.6, 0.75):
            pto = a + (c - a) * t
            ph = perimetro(tris_pele, pto, eixo, 0.12)
            ph_total = perimetro(tris_hy, pto, eixo, 0.12)
            if ph <= 0 or ph < 0.9 * ph_total:
                continue  # ali o Hunyuan esta coberto por roupa
            # perna do corpo em A: fatia na altura; o Hunyuan tem a mesma altura
            sc = extensao_corte(tris_corpo, eixo_fatia, pto[eixo_fatia], sinal)
            sh = extensao_corte(tris_pele, eixo_fatia, pto[eixo_fatia], sinal)
            if DEPURAR:
                print('   ', nome, 't', t, 'alt', round(float(pto[eixo_fatia]), 3), 'corpo', sc and round(sc, 3), 'hy', sh and round(sh, 3))
            if sc and sh:
                razoes.append(sh / sc)
        if not razoes:
            relatorio[nome] = 'coberto pela roupa'
            continue
        fator = float(np.clip(np.median(razoes), *limites))
        relatorio[nome] = round(fator, 3)
        ab = c - a
        t = ((co - a) @ ab) / (ab @ ab)
        proj = a + np.outer(np.clip(t, 0, 1), ab)
        deslocar += (w[:, None] * (fator - 1.0)) * (co - proj)
    novo = co + deslocar
    inv = np.linalg.inv(mw)
    loc = novo @ inv[:3, :3].T + inv[:3, 3]
    corpo.data.vertices.foreach_set('co', loc.ravel())
    corpo.data.update()
    return relatorio
