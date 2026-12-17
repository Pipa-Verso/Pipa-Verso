# 29/10/2026 — tênis baixo (court / dunk) feito do zero sobre o pé do nosso avatar, pelas MEDIDAS do tênis do catálogo
# (Ref_tenis_F: largura e altura fatia a fatia; sola abaixo de z=0 como o Genies faz). A malha do catálogo é facetada,
# então o tênis é construído por seções: cabedal em superelipse (aberto na boca, fechado na biqueira/gáspea), língua,
# colarinho dobrado, sola com borda e cadarço cruzado. Pé esquerdo (x>0) e espelho.
import bmesh, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import bpy

# y, x_min, x_max, z_topo  (medido em Ref_tenis_F, pé esquerdo)
TAB = np.array([
    [-0.205, 0.052, 0.068, 0.012], [-0.200, 0.040, 0.080, 0.016], [-0.18, 0.025, 0.098, 0.030], [-0.16, 0.016, 0.109, 0.042],
    [-0.14, 0.015, 0.116, 0.048], [-0.12, 0.014, 0.118, 0.056], [-0.10, 0.013, 0.118, 0.067], [-0.08, 0.015, 0.118, 0.083],
    [-0.06, 0.018, 0.117, 0.096], [-0.04, 0.022, 0.115, 0.106], [-0.02, 0.023, 0.109, 0.110], [0.00, 0.020, 0.106, 0.078],
    [0.02, 0.020, 0.104, 0.069], [0.04, 0.019, 0.103, 0.069], [0.06, 0.020, 0.099, 0.073], [0.08, 0.026, 0.093, 0.086],
    [0.095, 0.042, 0.077, 0.080], [0.101, 0.052, 0.068, 0.060]])
Y_BOCA = -0.012          # da língua para trás a boca fica aberta (o pé entra)
Z0 = 0.004               # base do cabedal (escondida dentro da sola)
Z_SOLA_TOPO = 0.012; Z_SOLA_BAIXO = -0.021


def perfil(y):
    t = np.array([np.interp(y, TAB[:, 0], TAB[:, k]) for k in (1, 2, 3)])
    xmin, xmax, zt = t; return (xmin + xmax) / 2, (xmax - xmin) / 2, zt


def colar(y):
    """Altura da boca nas laterais (baixa no tornozelo, sobe atrás na aba do calcanhar)."""
    return float(np.interp(y, [Y_BOCA, 0.0, 0.03, 0.06, 0.085, 0.101], [0.095, 0.072, 0.064, 0.068, 0.082, 0.070]))


def secao(y, a, n=3.2):
    """Ponto da seção em y no ângulo a (0 = lado de dentro na base, pi = lado de fora na base)."""
    xc, w, zt = perfil(y)
    c, s = np.cos(a), np.sin(a)
    x = xc - w * np.sign(c) * abs(c) ** (2 / n)
    z = Z0 + (zt - Z0) * abs(s) ** (2 / n)
    return Vector((x, y, z))


def a_da_altura(y, z, n=3.2):
    xc, w, zt = perfil(y)
    s = min(1.0, max(0.0, (z - Z0) / max(1e-4, zt - Z0)))
    return float(np.arcsin(s ** (n / 2)))


def ys():
    a = np.linspace(-0.205, 0.101, 64)
    return a


def cabedal(bm, lay, M=40):
    Y = ys(); fil = []
    for y in Y:
        if y < Y_BOCA:
            A = np.linspace(0, np.pi, M)
        else:
            ac = a_da_altura(y, colar(y))
            A = np.concatenate([np.linspace(0, ac, M // 2), np.linspace(np.pi - ac, np.pi, M // 2)])
        fil.append([bm.verts.new(secao(y, a)) for a in A])
    for i in range(len(Y) - 1):
        aberto = Y[i + 1] >= Y_BOCA
        for k in range(M - 1):
            if aberto and k == M // 2 - 1: continue
            f = bm.faces.new((fil[i][k], fil[i + 1][k], fil[i + 1][k + 1], fil[i][k + 1])); f[lay] = 0
    # biqueira e calcanhar: tampas em leque
    for idx, sinal in ((0, 1), (len(Y) - 1, -1)):
        anel = fil[idx]; c = sum((v.co for v in anel), Vector()) / len(anel)
        c.y += -0.004 * sinal; cv = bm.verts.new(c)
        for k in range(M - 1):
            if idx == len(Y) - 1 and k == M // 2 - 1: continue
            vs = (anel[k], anel[k + 1], cv) if sinal > 0 else (anel[k + 1], anel[k], cv)
            try:
                f = bm.faces.new(vs); f[lay] = 0
            except ValueError:
                pass
    return fil


def colarinho(bm, lay, fil, M=40, raio=0.0045, fundo=0.012):
    """Boca acolchoada: a borda vira um rolo de 9 mm (meia-volta para fora e para dentro) e desce 12 mm por dentro (forro)."""
    import camisa
    lacos = [l for l in camisa.lacos_borda(bm) if max(v.co.z for v in l) > 0.05]
    if not lacos: return
    laco = max(lacos, key=len); n = len(laco)
    for _ in range(12):                                   # borda lisa (o afastamento do pé deixava dentes)
        cs = [v.co.copy() for v in laco]
        for i in range(n): laco[i].co = (cs[i - 2] + cs[i - 1] * 2 + cs[i] * 2 + cs[(i + 1) % n] * 2 + cs[(i + 2) % n]) / 8
    c = sum((v.co for v in laco), Vector()) / n
    fora = []
    for v in laco:
        d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); fora.append(d.normalized() if d.length > 1e-6 else Vector((1, 0, 0)))
    base = [v.co.copy() for v in laco]
    fileiras = [laco]
    for phi in np.linspace(np.pi / 6, np.pi, 6):
        fileiras.append([bm.verts.new(base[i] + fora[i] * (raio * np.sin(phi)) * 0.0 + Vector((0, 0, raio * np.sin(phi))) - fora[i] * raio * (1 - np.cos(phi)))
                         for i in range(n)])
    for f_ in (0.5, 1.0):
        fileiras.append([bm.verts.new(base[i] - fora[i] * 2 * raio - Vector((0, 0, fundo * f_))) for i in range(n)])
    for a_, b_ in zip(fileiras[:-1], fileiras[1:]):
        for i in range(n):
            j = (i + 1) % n
            try:
                f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = 2
            except ValueError:
                pass


def sola(bm, lay, folga=0.0035, M=28):
    Y = ys(); fil = []
    for y in Y:
        xc, w, _ = perfil(y); w += folga
        pts = []
        for a in np.linspace(0, 2 * np.pi, M, endpoint=False):
            c, s = np.cos(a), np.sin(a)
            x = xc + (w) * np.sign(c) * abs(c) ** (2 / 5)
            zm = (Z_SOLA_TOPO + Z_SOLA_BAIXO) / 2; hz = (Z_SOLA_TOPO - Z_SOLA_BAIXO) / 2
            z = zm + hz * np.sign(s) * abs(s) ** (2 / 5)
            pts.append(Vector((x, y, z)))
        fil.append([bm.verts.new(p) for p in pts])
    for i in range(len(Y) - 1):
        for k in range(M):
            f = bm.faces.new((fil[i][k], fil[i][(k + 1) % M], fil[i + 1][(k + 1) % M], fil[i + 1][k])); f[lay] = 1
    for idx, sinal in ((0, 1), (len(Y) - 1, -1)):       # pontas da sola: 2 anéis menores (arredonda) e o centro
        anel = fil[idx]; c = sum((v.co for v in anel), Vector()) / M
        aneis = [anel]
        for s_, dy in ((0.70, 0.0025), (0.35, 0.0040)):
            aneis.append([bm.verts.new(c + (v.co - c) * s_ - Vector((0, dy * sinal, 0))) for v in anel])
        cc = c.copy(); cc.y -= 0.0045 * sinal; cv = bm.verts.new(cc)
        for a_, b_ in zip(aneis[:-1], aneis[1:]):
            for k in range(M):
                vs = (a_[(k + 1) % M], a_[k], b_[k], b_[(k + 1) % M]) if sinal > 0 else (a_[k], a_[(k + 1) % M], b_[(k + 1) % M], b_[k])
                bm.faces.new(vs)[lay] = 1
        ult = aneis[-1]
        for k in range(M):
            vs = (ult[(k + 1) % M], ult[k], cv) if sinal > 0 else (ult[k], ult[(k + 1) % M], cv)
            bm.faces.new(vs)[lay] = 1


def lingua(bm, lay, M=14, esp=0.005):
    """Língua acolchoada (5 mm) DEITADA na frente do tornozelo: cada ponto acha a pele por um raio de frente e fica 3 mm
    à frente dela; começa escondida sob a gáspea e passa 1,5 cm acima da boca (29/10: tábua solta no ar)."""
    o = bpy.data.objects['Corpo_F_6_pele']; me = o.data
    pe = BVHTree.FromPolygons([o.matrix_world @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    Z = np.linspace(0.080, 0.113, 10); xc0, w0, _ = perfil(-0.03); w0 *= 0.44; cima, baixo = [], []
    for j_, z in enumerate(Z):
        s = j_ / (len(Z) - 1); w = w0 * (1 - 0.10 * s) * (1 - 0.55 * max(0.0, (s - 0.6) / 0.4) ** 2); lc, lb = [], []   # ponta redonda
        for t_ in np.linspace(-1, 1, M):
            x = xc0 + w * t_
            h = pe.ray_cast(Vector((x, -0.3, z)), Vector((0, 1, 0)), 0.6)
            ypele = h[0].y if h[0] is not None else 0.0
            yb = ypele - 0.003 - 0.004 * (1 - t_ * t_)        # meio um pouco mais à frente (acolchoado)
            k_ = len(lb)
            if baixo: yb = min(yb, baixo[-1][k_].co.y + 0.0035)   # sobe deitando devagar (a pele foge para trás no topo)
            lb.append(bm.verts.new(Vector((x, yb, z)))); lc.append(bm.verts.new(Vector((x, yb - esp * (1 - 0.6 * t_ * t_), z))))
        cima.append(lc); baixo.append(lb)
    for i_ in range(len(Z) - 1):
        for k in range(M - 1):
            bm.faces.new((cima[i_][k], cima[i_ + 1][k], cima[i_ + 1][k + 1], cima[i_][k + 1]))[lay] = 3
            bm.faces.new((baixo[i_][k], baixo[i_][k + 1], baixo[i_ + 1][k + 1], baixo[i_ + 1][k]))[lay] = 3
        for k in (0, M - 1):
            a, b = (cima, baixo) if k == 0 else (baixo, cima)
            bm.faces.new((a[i_][k], b[i_][k], b[i_ + 1][k], a[i_ + 1][k]))[lay] = 3
    for k in range(M - 1):
        bm.faces.new((cima[-1][k], baixo[-1][k], baixo[-1][k + 1], cima[-1][k + 1]))[lay] = 3


def cadarco(bm, lay, tag=8):
    import detalhes as dt
    sup = BVHTree.FromBMesh(bm)
    for k in range(6):
        y = -0.098 + k * 0.014
        xc, w, zt = perfil(y); meia = 0.020
        for s in (1, -1):
            pts = []
            for t in np.linspace(0, 1, 8):
                x = xc + meia * (2 * t - 1) * s; yy = y + 0.005 * (2 * t - 1)
                h = sup.ray_cast(Vector((x, yy, 0.3)), Vector((0, 0, -1)), 0.5)
                if h[0] is not None: pts.append(h[0] + Vector((0, 0, 0.0018 + 0.0012 * (s > 0))))
            if len(pts) > 3:                                # tira pontos que caíram fora da gáspea (raio escapou)
                zm = float(np.median([p_.z for p_ in pts])); pts = [p_ for p_ in pts if abs(p_.z - zm) < 0.012]
            if len(pts) > 3:
                dt.tubo(bm, pts, 0.0019, seg=6, tag=tag)


def afastar_do_pe(bm, folga=0.004):
    o = bpy.data.objects['Corpo_F_6_pele']; me = o.data
    pe = BVHTree.FromPolygons([o.matrix_world @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    bm.normal_update(); n = 0
    for v in bm.verts:
        h = pe.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < folga and (v.co - h[0]).length < 0.03:
            v.co = h[0] + h[1] * folga; n += 1
    return n


def espelhar(bm):
    lay = bm.faces.layers.int.get('peca')
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    r = bmesh.ops.duplicate(bm, geom=geom)
    vs = [g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)]
    for v in vs: v.co.x = -v.co.x
    fs = [g for g in r['geom'] if isinstance(g, bmesh.types.BMFace)]
    bmesh.ops.reverse_faces(bm, faces=fs)


def montar():
    bm = bmesh.new(); lay = bm.faces.layers.int.new('peca')
    fil = cabedal(bm, lay)
    for _ in range(3):                                    # alisa o cabedal ao longo do pé
        novos = {}
        for v in bm.verts:
            if v.is_boundary: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.6 + sum(viz, Vector()) / len(viz) * 0.4
        for v, c in novos.items(): v.co = c
    print('  afastados do pé', afastar_do_pe(bm))
    colarinho(bm, lay, fil)
    lingua(bm, lay)
    sola(bm, lay)
    cadarco(bm, lay)
    espelhar(bm)
    return bm


# ---- chinelo slide (29/10): palmilha/sola anatômica + tira larga sobre o peito do pé
def tira(bm, lay, y0=-0.115, y1=-0.035, esp=0.007, folga=0.006, M=26, N=12, tag=0):
    """Tira do slide: casca de 'esp' sobre o peito do pé (folga da pele), presa nas bordas da sola dos dois lados."""
    o = bpy.data.objects['Corpo_F_6_pele']; me = o.data
    pe = BVHTree.FromPolygons([o.matrix_world @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    fora, dentro = [], []
    for j, y in enumerate(np.linspace(y0, y1, N)):
        xc, w, _ = perfil(y); w += 0.002
        lf, ld = [], []; pts = []
        for a in np.linspace(0, np.pi, M):
            c, s = np.cos(a), np.sin(a)
            x = xc - (w - 0.004) * np.sign(c) * abs(c) ** 0.5     # lados descem quase retos até a sola
            h = pe.ray_cast(Vector((x, y, 0.25)), Vector((0, 0, -1)), 0.4)
            zp = h[0].z + folga if h[0] is not None else Z_SOLA_TOPO - 0.003
            pts.append([x, max(Z_SOLA_TOPO - 0.003, zp), c, s])
        zz = [p_[1] for p_ in pts]
        for _ in range(6): zz = [zz[0]] + [(zz[k - 1] + 2 * zz[k] + zz[k + 1]) / 4 for k in range(1, M - 1)] + [zz[-1]]
        zz[0] = zz[-1] = Z_SOLA_TOPO - 0.003
        for (x, _, c, s), z in zip(pts, zz):
            ld.append(bm.verts.new(Vector((x, y, z)))); lf.append(bm.verts.new(Vector((x - np.sign(c) * esp * abs(c), y, z + esp * s))))
        fora.append(lf); dentro.append(ld)
    for i in range(N - 1):
        for k in range(M - 1):
            bm.faces.new((fora[i][k], fora[i + 1][k], fora[i + 1][k + 1], fora[i][k + 1]))[lay] = tag
            bm.faces.new((dentro[i][k], dentro[i][k + 1], dentro[i + 1][k + 1], dentro[i + 1][k]))[lay] = tag
    for i in (0, N - 1):                                 # bordas da tira (frente e trás), arredondadas pela espessura
        for k in range(M - 1):
            a, b = (fora, dentro) if i == 0 else (dentro, fora)
            bm.faces.new((a[i][k], a[i][k + 1], b[i][k + 1], b[i][k]))[lay] = tag


def montar_slide():
    global Z_SOLA_TOPO, Z_SOLA_BAIXO
    zt0, zb0 = Z_SOLA_TOPO, Z_SOLA_BAIXO
    Z_SOLA_TOPO, Z_SOLA_BAIXO = 0.004, -0.026            # o pé pisa na palmilha (z≈0), sola grossa por baixo
    try:
        bm = bmesh.new(); lay = bm.faces.layers.int.new('peca')
        sola(bm, lay, folga=0.006)
        tira(bm, lay)
        espelhar(bm)
    finally:
        Z_SOLA_TOPO, Z_SOLA_BAIXO = zt0, zb0
    return bm
