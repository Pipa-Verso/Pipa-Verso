# Laje Nova — ruas v2 (05/10/2026): asfalto unido nos cruzamentos, calçadas recortadas pelo asfalto (meio-fio),
# rampa em S como bifurcação da rua alta (cava o patamar alto), sinalização, bocas de lobo e bueiros.
import bpy, bmesh, math, random, sys
from mathutils import Vector
D = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
if D not in sys.path: sys.path.insert(0, D)
from ln_geo import *
from ln_planta import *
from ln_base import M, srgb, limpar, pm

# ------------------------------------------------------------------ perfil de cota
def _concordancia(t, e=0.15):
    """rampa linear com concordância parabólica nas pontas (inclinação máx. = média / (1 - e))"""
    if t <= e: return t * t / (2 * e * (1 - e))
    if t >= 1 - e: return 1 - (1 - t) * (1 - t) / (2 * e * (1 - e))
    return (t - e / 2) / (1 - e)

def perfil_z(pts_m, perfil, linear=False):
    L = [0.0]
    for i in range(1, len(pts_m)): L.append(L[-1] + (Vector(pts_m[i][:2]) - Vector(pts_m[i - 1][:2])).length)
    def Lf(i):                                                      # índice fracionário entre pontos de controle
        k = min(int(i), len(L) - 2); return L[k] + (L[k + 1] - L[k]) * (i - k)
    ks = [(Lf(i), z) for i, z in perfil]
    zs = []
    for l in L:
        if l <= ks[0][0]: zs.append(ks[0][1]); continue
        if l >= ks[-1][0]: zs.append(ks[-1][1]); continue
        for (l0, z0), (l1, z1) in zip(ks, ks[1:]):
            if l0 <= l <= l1:
                t = (l - l0) / max(l1 - l0, 1e-6); t = _concordancia(t) if linear else t * t * (3 - 2 * t)   # suaviza início e fim
                zs.append(z0 + (z1 - z0) * t); break
    return zs

def linha(px, perfil, passo=0.8, linear=False):
    m = pm(px); zs = perfil_z(m, perfil, linear)
    pts = catmull([(x, y, z) for (x, y), z in zip(m, zs)], passo)
    # 06/10: o spline passava um pouco do perfil (no fim da rua média o asfalto ficava 1 cm ABAIXO do chão)
    zmin, zmax = min(z for _, z in perfil), max(z for _, z in perfil)
    return [(x, y, min(zmax, max(zmin, z))) for x, y, z in pts]

def todas_linhas():
    ls = {nome: (linha(px, perfil), larg, calc, pontas) for nome, px, larg, calc, perfil, pontas in RUAS}
    pr = linha(RAMPA, RAMPA_PERFIL, 0.6, linear=True)
    d = (Vector(pr[-1][:2]) - Vector(pr[-2][:2])).normalized()
    pr = pr + [(*(Vector(pr[-1][:2]) + d * k), pr[-1][2]) for k in (1.0, 2.0)]   # entra na rua média
    ls["Rampa_S"] = (pr, RAMPA_LARG, 0.0, ())
    return ls

# ------------------------------------------------------------------ sólidos (fechados, para booleanas)
def faixa_solida(bm, pts, a, b, h, zfun_base, m_topo=0, m_lado=1, i0=0, i1=None):
    """faixa entre desvios a..b; topo z+h; base zfun_base(z); fechada (topo, base, lados, pontas)"""
    i1 = len(pts) if i1 is None else i1
    pts = pts[i0:i1]; ns = normais(pts)
    if len(pts) < 2: return
    ta, tb, ba, bb_ = [], [], [], []
    for p, n in zip(pts, ns):
        pa = Vector(p[:2]) + n * a; pb = Vector(p[:2]) + n * b; z = p[2]
        ta.append(bm.verts.new((pa.x, pa.y, z + h))); tb.append(bm.verts.new((pb.x, pb.y, z + h)))
        ba.append(bm.verts.new((pa.x, pa.y, zfun_base(z)))); bb_.append(bm.verts.new((pb.x, pb.y, zfun_base(z))))
    def f(vs, m):
        try: bm.faces.new(vs).material_index = m
        except ValueError: pass
    for i in range(len(pts) - 1):
        f((ta[i], tb[i], tb[i + 1], ta[i + 1]), m_topo)
        f((ba[i + 1], bb_[i + 1], bb_[i], ba[i]), m_lado)
        f((ba[i], ta[i], ta[i + 1], ba[i + 1]), m_lado)
        f((tb[i], bb_[i], bb_[i + 1], tb[i + 1]), m_lado)
    f((ba[0], bb_[0], tb[0], ta[0]), m_lado)
    f((ta[-1], tb[-1], bb_[-1], ba[-1]), m_lado)

def booleano(alvo, cortador, op):
    mod = alvo.modifiers.new("bool", 'BOOLEAN'); mod.operation = op; mod.solver = 'EXACT'; mod.object = cortador
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(alvo.evaluated_get(dg))
    alvo.modifiers.remove(mod); velho = alvo.data; alvo.data = me; bpy.data.meshes.remove(velho)
    return alvo

def tmp(nome, bm, mats, col):
    ob = objeto(nome, bm, mats, col); return ob

def base_ruas(z):
    return z - 0.6

# ------------------------------------------------------------------ etapa
def etapa_ruas():
    col = limpar("LN_Ruas"); limpar("LN_Rampa"); rnd = random.Random(21)
    ls = todas_linhas()
    m_asf, m_cal, m_mf, m_fx, m_am, m_fer = M("asfalto"), M("calcada"), M("meiofio"), M("faixa"), mat("LN_Faixa_amarela", srgb("e8b923"), 0.6), M("ferro")
    # 1) asfalto: um sólido por via, depois união
    asf = []
    for nome, (pts, larg, calc, pontas) in ls.items():
        bm = bmesh.new()
        zb = (lambda z: Z_MEDIO - 0.3) if nome == "Rampa_S" else (lambda z: z - 0.6)
        if nome == "Rua_Media": zb = lambda z: -0.6
        faixa_solida(bm, pts, -larg / 2, larg / 2, 0.03, zb, 0, 1)
        asf.append(objeto("tmp_asf_" + nome, bm, [m_asf, m_mf], col))
    asfalto = asf[0]
    for o in asf[1:]:
        booleano(asfalto, o, 'UNION')
    for o in asf[1:]: bpy.data.objects.remove(o, do_unlink=True)
    asfalto.name = "Asfalto"
    # 2) calçadas exatas: calc_calcadas.py (shapely) = faixas de calçada menos todo o asfalto -> calcadas.json
    import json, os
    from mathutils import kdtree, geometry
    arq = os.path.join(D, "calcadas.json")
    cj = json.load(open(arq))
    pts_z = [p for n2, (p2, l2, c2, _) in ls.items() if c2 > 0 for p in p2]
    kd = kdtree.KDTree(len(pts_z))
    for i, p in enumerate(pts_z): kd.insert((p[0], p[1], 0), i)
    kd.balance()
    def zc(x, y): return pts_z[kd.find((x, y, 0))[1]][2] + 0.15
    bm = bmesh.new()
    for aneis in cj["celulas"]:
        vs = [[bm.verts.new((x, y, zc(x, y))) for x, y in an] for an in aneis]
        tris = geometry.tessellate_polygon([[v.co for v in an] for an in vs])
        plano = [v for an in vs for v in an]
        for t in tris:
            try:
                f = bm.faces.new([plano[i] for i in t]); f.material_index = 0
                if f.normal.z < 0: f.normal_flip()
            except ValueError: pass
    for an in cj["bordas"]:                                   # meio-fio / guia: face lateral de cada borda
        n = len(an)
        for i in range(n):
            (x0, y0), (x1, y1) = an[i], an[(i + 1) % n]
            z0, z1 = zc(x0, y0), zc(x1, y1)
            try:
                bm.faces.new([bm.verts.new((x0, y0, z0 - 0.75)), bm.verts.new((x1, y1, z1 - 0.75)),
                              bm.verts.new((x1, y1, z1)), bm.verts.new((x0, y0, z0))]).material_index = 1
            except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.001)
    calcada = objeto("Calcadas", bm, [m_cal, m_mf], col)
    cort = []
    pts_r = ls["Rampa_S"][0]   # o rebaixo da rampa já vem no contorno do patamar alto (calc_rebaixo.py -> ln_rebaixo.json)
    for o in cort: bpy.data.objects.remove(o, do_unlink=True)
    # 5) guarda-corpos da rampa: lado de fora (sul/leste) depois da boca; lado de dentro só fora do rebaixo
    bm = bmesh.new(); L = 0.0; inicio = None; alto_m = pm(NIVEL_ALTO)
    from ln_predios import dentro
    ns = normais(pts_r); trechos = {1: [], -1: []}; cur = {1: [], -1: []}
    # 20/10 (T15, Eduardo: "mureta sem sentido no meio da rua"): desde a alça de 06/10 a rampa termina ~20 m PLANA
    # (z = 6) correndo junto da Rua_Media; o critério antigo (Lfim > 9) deixava duas muretas curvas de 1,1 m sobre o
    # asfalto e a calçada da rua média. Agora a mureta só existe onde há DESNÍVEL REAL do lado de fora (rampa
    # >= 0,5 m acima do patamar médio) e nunca sobre o asfalto/calçada de outra via.
    def sobre_outra_via(q):
        for n2, (p2, l2, c2, _) in ls.items():
            if n2 == "Rampa_S": continue
            for r in p2:
                if (Vector(r[:2]) - q).length < l2 / 2 + c2 + 0.3: return True
        return False
    for i, p in enumerate(pts_r):
        if i: L += (Vector(p[:2]) - Vector(pts_r[i - 1][:2])).length
        for lado in (1, -1):
            q = Vector(p[:2]) + ns[i] * lado * (RAMPA_LARG / 2 + 0.6)
            ok = L > 16 and p[2] - Z_MEDIO >= 0.5 and not dentro(q, alto_m) and not sobre_outra_via(q)
            if ok: cur[lado].append(i)
            elif cur[lado]: trechos[lado].append(cur[lado]); cur[lado] = []
    for lado in (1, -1):
        if cur[lado]: trechos[lado].append(cur[lado])
        for t in trechos[lado]:
            if len(t) < 2: continue
            a, b = (RAMPA_LARG / 2, RAMPA_LARG / 2 + 0.3) if lado > 0 else (-RAMPA_LARG / 2 - 0.3, -RAMPA_LARG / 2)
            faixa_solida(bm, pts_r, a, b, GUARDA, lambda z: z - 0.4, 0, 0, t[0], t[-1] + 1)
    objeto("Rampa_Guarda_corpos", bm, [M("muro_claro")], col)
    # 6) sinalização: tracejado amarelo (fora dos cruzamentos), faixas de pedestre, bocas de lobo, bueiros
    def em_outra(q, propria):
        for n2, (p2, l2, c2, _) in ls.items():
            if n2 == propria: continue
            for r in p2[::3]:
                if (Vector(r[:2]) - Vector(q[:2])).length < l2 / 2 + 3.0 and abs(r[2] - q[2]) < 1.0: return True
        return False
    # 05/10 (Eduardo: "as listras estão saltando do asfalto"): sinalização é PINTURA — película fina (6 mm) colada na
    # superfície do asfalto. Cada marca é uma grade cujos vértices são projetados no asfalto (ray-cast), então
    # acompanha ladeira, rampa e abaulamento; antes eram caixas horizontais e as pontas saíam do chão em rampa.
    from mathutils.bvhtree import BVHTree
    _dg = bpy.context.evaluated_depsgraph_get(); _arv = BVHTree.FromObject(asfalto, _dg)
    _mw = asfalto.matrix_world; _mi = _mw.inverted()
    def z_asf(x, y, zref):
        h = _arv.ray_cast(_mi @ Vector((x, y, zref + 1.5)), (_mi.to_3x3() @ Vector((0, 0, -1))).normalized(), 4.0)
        return (_mw @ h[0]).z if h[0] is not None else zref + 0.03
    def pintura(bm_, c, comp, lg, ang, zref, mi, alt=0.006):
        d = Vector((math.cos(ang), math.sin(ang))); n = Vector((-d.y, d.x))
        nu = max(1, int(math.ceil(comp / 0.5))); nv = max(1, int(math.ceil(lg / 0.5)))
        g = []
        for i in range(nu + 1):
            lin = []
            for j in range(nv + 1):
                q = Vector(c[:2]) + d * (-comp / 2 + comp * i / nu) + n * (-lg / 2 + lg * j / nv)
                lin.append(bm_.verts.new((q.x, q.y, z_asf(q.x, q.y, zref) + alt)))
            g.append(lin)
        for i in range(nu):
            for j in range(nv):
                f = bm_.faces.new((g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1])); f.material_index = mi
    bm = bmesh.new()
    for nome, (pts, larg, calc, pontas) in ls.items():
        amostras = reamostrar(pts, 4.0)
        for q in amostras[1:-1]:
            if em_outra(q, nome): continue
            j = min(range(len(pts)), key=lambda k: (Vector(pts[k][:2]) - Vector(q[:2])).length)
            d = Vector(pts[min(j + 1, len(pts) - 1)][:2]) - Vector(pts[max(j - 1, 0)][:2])
            pintura(bm, q, 2.0, 0.12, math.atan2(d.y, d.x), q[2], 1)
    # faixas de pedestre: nas bocas das ruas que entroncam + pontos de travessia
    def zebra(p, d, larg):
        d = Vector(d).normalized(); n = Vector((-d.y, d.x)); k = 0.45
        while k < larg - 0.3:
            c = Vector(p[:2]) + n * (-larg / 2 + k)
            pintura(bm, c, 3.0, 0.45, math.atan2(d.y, d.x), p[2], 0); k += 0.9
    def ponto_em(nome, frac_m):
        pts = ls[nome][0]; acc = 0.0
        sentido = 1 if frac_m >= 0 else -1; seq = pts if sentido > 0 else pts[::-1]; alvo = abs(frac_m)
        for i in range(len(seq) - 1):
            l = (Vector(seq[i + 1][:2]) - Vector(seq[i][:2])).length
            if acc + l >= alvo:
                t = (alvo - acc) / l; p = Vector(seq[i]).lerp(Vector(seq[i + 1]), t)
                return p, Vector(seq[i + 1][:2]) - Vector(seq[i][:2])
            acc += l
        return Vector(seq[-1]), Vector(seq[-1][:2]) - Vector(seq[-2][:2])
    for nome, dist in (("Rua_Viela", -9.0), ("Rua_Direita", -9.5), ("Rua_Media", -10.0), ("Rampa_S", -8.0)):
        p, d = ponto_em(nome, dist); zebra(p, d, ls[nome][1])
    for nome, px in (("Rua_Baixa", 775), ("Rua_Baixa", 430), ("Rua_Baixa", 1250), ("Rua_Alta", 590), ("Rua_Alta", 1215), ("Rua_Media", 590)):
        pts = ls[nome][0]; x = P(px, 0)[0]
        j = min(range(len(pts)), key=lambda k: abs(pts[k][0] - x) + (0 if nome != "Rua_Media" else abs(pts[k][2] - Z_MEDIO) * 10))
        d = Vector(pts[min(j + 1, len(pts) - 1)][:2]) - Vector(pts[max(j - 1, 0)][:2]); zebra(pts[j], d, ls[nome][1])
    objeto("Sinalizacao", bm, [m_fx, m_am], col)
    # bocas de lobo junto ao meio-fio e tampas de bueiro no asfalto
    bm = bmesh.new()
    for nome, (pts, larg, calc, pontas) in ls.items():
        if calc <= 0: continue
        ns = normais(pts)
        for k, q in enumerate(reamostrar(pts, 22.0)[1:-1]):
            j = min(range(len(pts)), key=lambda i: (Vector(pts[i][:2]) - Vector(q[:2])).length)
            if em_outra(q, nome): continue
            lado = 1 if k % 2 else -1; n = ns[j] * lado; d = Vector((n.y, -n.x))
            c = Vector(q[:2]) + n * (larg / 2 - 0.35)
            pintura(bm, c, 0.9, 0.5, math.atan2(d.y, d.x), q[2], 0, 0.01)
            if k % 3 == 0:
                cb = Vector(q[:2]) + n * (larg / 4); zt = z_asf(cb.x, cb.y, q[2])
                cilindro(bm, cb, 0.32, zt - 0.02, zt + 0.01, 0, 16)
    objeto("Bueiros", bm, [m_fer], col)
    print("ruas v2 ok:", len(ls), "vias")

ETAPAS = {"ruas": etapa_ruas}
