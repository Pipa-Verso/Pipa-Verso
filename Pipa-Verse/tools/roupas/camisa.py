# 29/10/2026 — camisa de uniforme (gari e policial) pelo método do Genies, sobre o NOSSO corpo (= manequim Genies).
# Parte da guia LT2 (casca de camisa com o fluxo de arestas do manequim) e fica ENTRE LT1 e LT2, por cima da LB1:
#   1) LT2 suavizada (Catmull-Clark 1x) para não ficar facetada;
#   2) manga cortada no comprimento da foto, num anel perpendicular ao braço, e aberta (manga curta cai solta);
#   3) tronco caindo reto do peito para baixo (camisa não cola na cintura) e barra reta;
#   4) folga: LT2 − 3 mm, nunca a menos de 5 mm da LT1.
# Gola, vista, bolsos, platinas, faixas e botões vêm em detalhes_camisa.py. Medidas em metros, frente = −Y.
import bpy, bmesh, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

OMBRO = {1: np.array([0.128, 0.067, 1.107]), -1: np.array([-0.128, 0.067, 1.107])}   # ArmTwist1Bind
COTOVELO = {1: np.array([0.307, 0.071, 1.004]), -1: np.array([-0.307, 0.071, 1.004])}  # ForeArmTwist1Bind
EIXO_TRONCO = np.array([0.0, 0.025])   # centro do tronco (x, y) visto de cima


def bvh_de(nome):
    o = bpy.data.objects[nome]; dg = bpy.context.evaluated_depsgraph_get()
    oe = o.evaluated_get(dg); me = oe.to_mesh()
    V = [o.matrix_world @ v.co for v in me.vertices]; F = [tuple(p.vertices) for p in me.polygons]
    oe.to_mesh_clear()
    return BVHTree.FromPolygons(V, F)


def malha_suave(nome, niveis=1):
    """Cópia da guia no espaço do mundo com Catmull-Clark aplicado."""
    o = bpy.data.objects[nome]
    tmp = o.copy(); tmp.data = o.data.copy(); bpy.context.scene.collection.objects.link(tmp)
    tmp.modifiers.clear(); s = tmp.modifiers.new('s', 'SUBSURF'); s.levels = niveis; s.render_levels = niveis
    s.quality = 3; s.uv_smooth = 'PRESERVE_BOUNDARIES'
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(dg), depsgraph=dg)
    me.transform(o.matrix_world)
    bpy.data.objects.remove(tmp, do_unlink=True)
    return me


def eixo_braco(lado):
    S, E = OMBRO[lado], COTOVELO[lado]
    return S, (E - S) / np.linalg.norm(E - S), np.linalg.norm(E - S)


def braco(p, rmax=0.07):
    """(lado, s, r) se o ponto é da manga (perto do eixo do braço, além do ombro), senão None."""
    lado = 1 if p[0] > 0 else -1
    S, ax, L = eixo_braco(lado)
    s = (p - S) @ ax; r = np.linalg.norm(p - (S + ax * s))
    if s > -0.01 and p[0] * lado > 0.15 and r < rmax: return lado, s, r
    return None


def _base_braco(ax):
    ref = np.array([0.0, 0.0, 1.0]); e1 = np.cross(ax, ref); e1 /= np.linalg.norm(e1); e2 = np.cross(ax, e1)
    return e1, e2


def ang_braco(d, ax):
    e1, e2 = _base_braco(ax)
    return np.arctan2(d @ e2, d @ e1) % (2 * np.pi)


NS, NA, DS = 44, 40, 0.005


def perfil_manga(ref, lado, s_fim):
    """Raio da manga de referência por (s, ângulo) — raio que sai do eixo do braço e bate na manga — alisado e sem abrir no fim."""
    S, ax, L = eixo_braco(lado); e1, e2 = _base_braco(ax)
    R = np.full((NS, NA), np.nan)
    for i in range(NS):
        s = i * DS
        for k in range(NA):
            a = 2 * np.pi * k / NA; d = e1 * np.cos(a) + e2 * np.sin(a)
            h = ref.ray_cast(Vector(S + ax * s), Vector(d), 0.12)
            if h[0] is not None: R[i, k] = (np.array(h[0]) - (S + ax * s)) @ d
    # buracos (além do fim da referência / axila): repete o último valor válido em s
    for k in range(NA):
        col = R[:, k]; ok = ~np.isnan(col)
        if ok.any(): R[:, k] = np.interp(np.arange(NS), np.where(ok)[0], col[ok])
    R = np.nan_to_num(R, nan=np.nanmedian(R))
    # nunca mais perto do braço que 8 mm (o raio às vezes batia em geometria interna da referência e puxava a boca para dentro)
    corpo = bvh_de('Corpo_F_6_pele'); rbraco = np.zeros((NS, NA))
    for i in range(NS):
        s = i * DS
        for k in range(NA):
            a = 2 * np.pi * k / NA; d = e1 * np.cos(a) + e2 * np.sin(a)
            h = corpo.ray_cast(Vector(S + ax * s), Vector(d), 0.12)
            rb = (np.array(h[0]) - (S + ax * s)) @ d if h[0] is not None else 0.035
            R[i, k] = max(R[i, k], rb + 0.008); rbraco[i, k] = rb
    for _ in range(4):                                   # alisa no ângulo (circular) e em s
        R = (np.roll(R, 1, 1) + 2 * R + np.roll(R, -1, 1)) / 4
        R[1:-1] = (R[:-2] + 2 * R[1:-1] + R[2:]) / 4
    # 29/10 (Eduardo: "a manga não precisa afinar, olha o modelo"): manga curta de farda é um TUBO LARGO E RETO — a seção
    # da cava (s = 3,5 cm) segue igual até a boca, meio arredondada, solta do braço (mín. 12 mm de folga)
    i0 = int(0.035 / DS)
    cava = R[i0].copy(); cava = 0.5 * cava + 0.5 * cava.mean()
    for i in range(i0 + 1, NS): R[i] = cava
    for i in range(NS):
        R[i] = np.maximum(R[i], rbraco[i] + 0.012)
    return R


def raio_manga(R, s, a, s_fim):
    fi = min(NS - 1.001, max(0.0, s / DS)); i = int(fi); f = fi - i
    fk = a / (2 * np.pi) * NA; k = int(fk) % NA; g = fk - int(fk)
    r0 = R[i, k] * (1 - g) + R[i, (k + 1) % NA] * g; r1 = R[i + 1, k] * (1 - g) + R[i + 1, (k + 1) % NA] * g
    return r0 * (1 - f) + r1 * f


def base(P):
    """Casca da camisa (bmesh no espaço do mundo) antes dos detalhes."""
    me = malha_suave('LT2_guide', 1)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    bm.verts.ensure_lookup_table()
    lt1 = bvh_de('LT1_guide'); lb1 = bvh_de('LB1_guide')
    # ---- 2) manga: corta além do comprimento e aplaina a borda num anel perpendicular ao braço
    for lado in (1, -1):
        S, ax, L = eixo_braco(lado)
        s_fim = P['manga'] * L
        # corte por plano (borda limpa num anel só), só na manga deste lado
        geo = [v for v in bm.verts if v.co.x * lado > 0.17]
        ed = [e for e in bm.edges if all(v.co.x * lado > 0.17 for v in e.verts)]
        fc = [f for f in bm.faces if all(v.co.x * lado > 0.17 for v in f.verts)]
        bmesh.ops.bisect_plane(bm, geom=geo + ed + fc, plane_co=Vector(S + ax * s_fim), plane_no=Vector(ax), clear_outer=True)
        bm.verts.ensure_lookup_table()
    # ---- 3) MEDIDAS: corpo e manga assentam na camisa de referência do Genies (feita para este avatar), 1,5 mm por fora
    #         dela; abaixo da barra dela a camisa continua reta. (29/10: a versão "cai reto do peito" sobre a LT2 ficou
    #         5 cm mais larga e 3 cm mais funda na cintura — reprovada como "botijão".)
    ref = bvh_de(P.get('ref', 'Ref_camisa_social_F_0_roupa'))
    z_ref = P.get('z_barra_ref', 0.700)
    for v in bm.verts:
        if v.co.z > 1.105: continue                       # decote/ombro alto: a gola cuida
        q = v.co.copy(); baixo = q.z < z_ref
        if baixo: q.z = z_ref
        h = ref.find_nearest(q)
        if h[0] is None: continue
        b = braco(np.array(h[0]))
        if b is not None:
            S, ax, L = eixo_braco(b[0]); fora = h[0] - Vector(S + ax * b[1])
        else:
            fora = Vector((h[0].x, h[0].y - 0.03, 0))
        nn = h[1] if h[1].dot(fora) > 0 else -h[1]
        alvo = h[0] + nn * 0.0015
        if baixo: alvo.z = v.co.z
        t_ = 1.0 if v.co.z < 1.08 else (1.105 - v.co.z) / 0.025
        v.co = v.co.lerp(alvo, t_)
    # ---- 3b) só no gari (P['manga_reta']): manga curta de farda como na FOTO — tubo largo e reto com a seção da cava até a
    #          boca, solta do braço; a do policial (aprovada) fica na medida da camisa do Genies
    if P.get('manga_reta'):
        for lado in (1, -1):
            S, ax, L = eixo_braco(lado); s_fim = P['manga'] * L
            R = perfil_manga(ref, lado, s_fim)
            for v in bm.verts:
                p = np.array(v.co); b = braco(p, 0.10 if (p - S) @ ax > 0.06 else 0.07)
                if b is None or b[0] != lado: continue
                s = b[1]
                if s < 0.015: continue
                c = S + ax * s; d = p - c; d = d - ax * (d @ ax); n = np.linalg.norm(d)
                if n < 1e-6: continue
                d /= n
                w = min(1.0, (s - 0.015) / 0.035); w = w * w * (3 - 2 * w)
                alvo = c + d * (raio_manga(R, s, ang_braco(d, ax), s_fim) + 0.0015)
                v.co = Vector(p + (alvo - p) * w)
    # ---- barra reta na altura pedida
    for v in bm.verts:                                   # a barra da LT2 sobe nos lados (0,657): baixa tudo antes do corte
        if v.is_boundary and v.co.z < 0.75: v.co.z = min(v.co.z, P['z_barra'] - 0.012)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, P['z_barra']), plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.0015)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0008)
    # o corte da barra deixou arestas de 10 cm na frente: divide para a barra ter a mesma densidade do resto
    longas = [e for e in bm.edges if e.calc_length() > 0.016 and all(v.co.z < P['z_barra'] + 0.03 for v in e.verts)]
    for e in longas:
        n = int(e.calc_length() / 0.012)
        if n >= 1: bmesh.ops.subdivide_edges(bm, edges=[e], cuts=n, use_grid_fill=False)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], quad_method='BEAUTY', ngon_method='BEAUTY')
    bmesh.ops.join_triangles(bm, faces=bm.faces[:], angle_face_threshold=0.6, angle_shape_threshold=0.9)
    bm.verts.ensure_lookup_table()
    # ---- 4) nunca a menos de 5 mm da LT1; por fora da LB1 (cobre o cós da calça)
    bm.normal_update()
    for v in bm.verts:
        if v.is_boundary and v.co.z > 1.1: continue
        hit = lt1.find_nearest(v.co)
        if hit[0] is not None:
            d = (v.co - hit[0]).dot(hit[1])
            if d < P['min_lt1']: v.co = v.co + hit[1] * (P['min_lt1'] - d)
        if 0.60 < v.co.z < 0.89:
            h2 = lb1.find_nearest(v.co)
            if h2[0] is not None and (v.co - h2[0]).dot(h2[1]) < 0.004: v.co = h2[0] + h2[1] * 0.004
    # alisa (Laplaciano leve) sem mexer nas bordas
    for _ in range(P.get('alisar', 6)):
        novos = {}
        for v in bm.verts:
            if v.is_boundary: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.5 + sum(viz, Vector()) / len(viz) * 0.5
        for v, c in novos.items(): v.co = c
    return bm


def endireitar_boca(bm, P, trecho=0.035, nang=48):
    """Boca da manga RETA e simétrica (29/10): a borda fica exatamente no plano perpendicular ao braço (s = s_fim) e os
    últimos 'trecho' metros da manga viram um tubo liso — raio por ângulo = média medida nas DUAS mangas (espelhada),
    alisada em volta. Assim as duas bocas saem iguais e sem ondulação."""
    perfis = {}
    for lado in (1, -1):
        S, ax, L = eixo_braco(lado); s_fim = P['manga'] * L; e1, e2 = _base_braco(ax)
        soma = np.zeros(nang); cont = np.zeros(nang)
        for v in bm.verts:
            p = np.array(v.co)
            if p[0] * lado < 0.17: continue
            s = (p - S) @ ax
            if s < s_fim - trecho or s > s_fim + 0.002: continue
            d = p - (S + ax * s); r = np.linalg.norm(d)
            if r > 0.12: continue
            a = np.arctan2(d @ e2, d @ e1)
            if lado < 0: a = -a                              # espelha para somar com o outro lado
            k = int((a % (2 * np.pi)) / (2 * np.pi) * nang) % nang
            soma[k] += r; cont[k] += 1
        perfis[lado] = (soma, cont)
    soma = perfis[1][0] + perfis[-1][0]; cont = perfis[1][1] + perfis[-1][1]
    R = np.where(cont > 0, soma / np.maximum(cont, 1), np.nan)
    ok = ~np.isnan(R); idx = np.arange(nang)
    R = np.interp(idx, np.r_[idx[ok] - nang, idx[ok], idx[ok] + nang], np.r_[R[ok], R[ok], R[ok]])
    for _ in range(6): R = (np.roll(R, 1) + 2 * R + np.roll(R, -1)) / 4
    for lado in (1, -1):
        S, ax, L = eixo_braco(lado); s_fim = P['manga'] * L; e1, e2 = _base_braco(ax)
        for v in bm.verts:
            p = np.array(v.co)
            if p[0] * lado < 0.17: continue
            s = (p - S) @ ax
            if s < s_fim - trecho - 0.01 or s > s_fim + 0.004: continue
            d = p - (S + ax * s); r = np.linalg.norm(d)
            if r > 0.12 or r < 1e-6: continue
            d /= r; a = np.arctan2(d @ e2, d @ e1); am = a if lado > 0 else -a
            fk = (am % (2 * np.pi)) / (2 * np.pi) * nang; k = int(fk) % nang; g = fk - int(fk)
            rr = R[k] * (1 - g) + R[(k + 1) % nang] * g
            w = min(1.0, max(0.0, (s - (s_fim - trecho - 0.01)) / 0.01))
            if v.is_boundary and abs(s - s_fim) < 0.006: s = s_fim; w = 1.0
            v.co = Vector((S + ax * s) + d * (r + (rr - r) * w))


def dobra_manga_regular(bm, P):
    """A dobra de dentro da boca da manga também vira um anel limpo: 12 mm para dentro da boca, 2,5 mm por dentro do tecido."""
    lay = bm.faces.layers.int.get('peca')
    ref = bvh_de(P.get('ref', 'Ref_camisa_social_F_0_roupa'))
    for lado in (1, -1):
        S, ax, L = eixo_braco(lado); s_fim = P['manga'] * L; R = perfil_manga(ref, lado, s_fim)
        vs = set(v for f in bm.faces if f[lay] == 10 for v in f.verts if v.co.x * lado > 0.18)
        for v in vs:
            p = np.array(v.co); s = (p - S) @ ax
            if s < s_fim - 0.02: continue
            c = S + ax * s; d = p - c; d = d - ax * (d @ ax); n = np.linalg.norm(d)
            if n < 1e-6: continue
            d /= n
            if abs(s - s_fim) < 0.0015:                      # anel da boca (já certo)
                continue
            s2 = s_fim - 0.012; c2 = S + ax * s2
            v.co = Vector(c2 + d * (raio_manga(R, s2, ang_braco(d, ax), s_fim) + 0.0015 - 0.0025))


GARI = dict(manga=0.80, z_barra=0.650, min_lt1=0.005, manga_reta=True)
POLICIAL = dict(manga=0.78, z_barra=0.655, min_lt1=0.005)


def objeto(nome, bm, colecao, cor):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); me.update()
    for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o, do_unlink=True)
    o = bpy.data.objects.new(nome, me)
    c = bpy.data.collections.get(colecao) or bpy.data.collections.new(colecao)
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    c.objects.link(o)
    mt = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); mt.use_nodes = True
    mt.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = cor
    mt.use_backface_culling = False
    o.data.materials.append(mt)
    return o


# ------------------------------------------------------------------ detalhes comuns (gola, bainhas, vista)
NUCA = np.array([0.0, 0.056, 1.138]); CABECA = np.array([0.0, 0.043, 1.254])
CIMA_PESCOCO = (CABECA - NUCA) / np.linalg.norm(CABECA - NUCA)


def lacos_borda(bm):
    """Laços de borda ordenados (listas de BMVert)."""
    feitos = set(); out = []
    for v0 in bm.verts:
        if not v0.is_boundary or v0 in feitos: continue
        laco = [v0]; feitos.add(v0); cur = v0
        while True:
            nx = [e.other_vert(cur) for e in cur.link_edges if e.is_boundary and e.other_vert(cur) not in feitos]
            if not nx: break
            cur = nx[0]; feitos.add(cur); laco.append(cur)
        out.append(laco)
    return out


def corpo_bvh():
    dg = bpy.context.evaluated_depsgraph_get(); V = []; F = []
    for n in ('Corpo_F_6_pele', 'Corpo_F_3_pele'):
        o = bpy.data.objects[n]; oe = o.evaluated_get(dg); me = oe.to_mesh(); b = len(V)
        V += [o.matrix_world @ v.co for v in me.vertices]; F += [tuple(i + b for i in p.vertices) for p in me.polygons]
        oe.to_mesh_clear()
    return BVHTree.FromPolygons(V, F)


def bainha(bm, laco, comp=0.012, esp=0.0025):
    """Dobra de uma fileira para dentro (espessura falsa do Genies), ângulo < 90°."""
    bm.normal_update()
    novos = []
    n = len(laco); antes = set(bm.faces)
    for i, v in enumerate(laco):
        tg = laco[(i + 1) % n].co - laco[i - 1].co
        if tg.length < 1e-5: tg = laco[(i + 2) % n].co - laco[i - 2].co
        tg = tg.normalized()
        d = v.normal.cross(tg).normalized()
        dentro = [e.other_vert(v).co for e in v.link_edges if not e.is_boundary]
        ref = (sum(dentro, Vector()) / len(dentro) - v.co) if dentro else Vector((0, 0, 1))
        if d.dot(ref) < 0: d = -d
        novos.append(bm.verts.new(v.co + d * comp - v.normal * esp))
    fechado = any(e.other_vert(laco[0]) == laco[-1] for e in laco[0].link_edges)
    for i in range(n if fechado else n - 1):
        j = (i + 1) % n
        try: bm.faces.new((laco[j], laco[i], novos[i], novos[j]))
        except ValueError: pass
    # a dobra é uma quina: aresta dura (senão a normal suavizada mistura frente e verso e a borda fica com uma faixa escura)
    for i in range(n if fechado else n - 1):
        e = bm.edges.get((laco[i], laco[(i + 1) % n]))
        if e: e.smooth = False
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    for f in bm.faces:
        if f not in antes: f[lay] = 10
    return novos


C_PESCOCO = Vector((0.0, 0.056, 0.0))


def raio_pescoco(corpo, ang, z):
    """Ponto do pescoço/ombro no ângulo (0 = +x, 90° = costas, 270° = frente) e altura z (raio horizontal do centro)."""
    d = Vector((np.cos(ang), np.sin(ang), 0.0)); o = Vector((0, C_PESCOCO.y, z)) + d * 0.3
    h = corpo.ray_cast(o, -d, 0.35)
    return (h[0], d) if h[0] is not None else (Vector((0, C_PESCOCO.y, z)) + d * 0.04, d)


def z_base(P, ang):
    """Altura da costura da gola: mais alta atrás, mais baixa na frente."""
    s = np.sin(ang)                          # +1 atrás (90°), −1 na frente (270°)
    if s >= 0: return P['z_gola_lados'] - (P['z_gola_lados'] - P['z_gola_costas']) * s * s
    f = -s
    return P['z_gola_lados'] - (P['z_gola_lados'] - P['z_gola_frente']) * f ** 3


def gola(bm, P):
    """Gola social: decote reposicionado, pé de gola (fecha na frente) e aba dobrada com as pontas da frente."""
    antes = set(bm.faces)
    r = _gola(bm, P)
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    for f in bm.faces:
        if f not in antes: f[lay] = 9
    return r


def _gola(bm, P):
    corpo = corpo_bvh()
    laco = max((l for l in lacos_borda(bm) if l[0].co.z > 1.1), key=len)
    ang = lambda v: np.arctan2(v.y - C_PESCOCO.y, v.x) % (2 * np.pi)
    laco.sort(key=lambda v: ang(v.co))
    n = len(laco)
    # 1) decote na linha da gola (7 mm fora do corpo)
    alvo = {}
    for v in laco:
        a = ang(v.co); p, d = raio_pescoco(corpo, a, z_base(P, a)); alvo[v] = p + d * P['folga_pescoco']
    # 2) arrasta o ombro junto (anéis próximos do decote), com peso que cai com a distância em arestas
    dist = {v: 0 for v in laco}; fila = list(laco)
    while fila:
        v = fila.pop(0)
        if dist[v] >= 8: continue
        for e in v.link_edges:
            w = e.other_vert(v)
            if w not in dist: dist[w] = dist[v] + 1; fila.append(w)
    desl = {v: alvo[v] - v.co for v in laco}
    for v, k in dist.items():
        if k == 0: continue
        prox = sorted(laco, key=lambda b: (b.co - v.co).length)[:6]
        ws = [1.0 / ((b.co - v.co).length ** 2 + 1e-5) for b in prox]
        dd = sum((desl[b] * w for b, w in zip(prox, ws)), Vector()) / sum(ws)
        v.co = v.co + dd * (1 - k / 9) ** 2
    for v in laco: v.co = alvo[v]
    lt1 = bvh_de('LT1_guide')
    for _ in range(12):
        novos = {}
        for v, k in dist.items():
            if k == 0: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.5 + sum(viz, Vector()) / len(viz) * 0.5
        for v, c in novos.items():
            h = lt1.find_nearest(c)
            if h[0] is not None and (c - h[0]).dot(h[1]) < P['min_lt1']: c = h[0] + h[1] * P['min_lt1']
            v.co = c
    # 3) pé de gola: 2 fileiras subindo, sempre a folga_pescoco do pescoço
    fileiras = [laco]
    for k in (1, 2):
        novo = []
        for v in laco:
            a = ang(v.co); p, d = raio_pescoco(corpo, a, z_base(P, a) + P['pe_gola'] * k / 2)
            novo.append(bm.verts.new(p + d * P['folga_pescoco']))
        fileiras.append(novo)
    for a_, b_ in zip(fileiras[:-1], fileiras[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a_[i], a_[j], b_[j], b_[i]))
    topo = fileiras[-1]
    # 4) aba: da dobra (topo do pé + 2,5 mm) até assentar no ombro, aberta na frente com as pontas
    i0 = min(range(n), key=lambda i: abs(ang(topo[i].co) - 1.5 * np.pi))   # frente
    ordem = [topo[(i0 + k) % n] for k in range(n)] + [topo[i0]]
    m = len(ordem); linhas = []
    for j in range(5):
        t = j / 4; lin = []
        for k, v in enumerate(ordem):
            a = ang(v.co) if 0 < k < m - 1 else 1.5 * np.pi
            u = k / (m - 1); frente = max(0.0, 1 - min(u, 1 - u) / 0.12); lado = 1 if u < 0.5 else -1
            dobra = v.co + Vector((np.cos(a), np.sin(a), 0)) * 0.0025 + Vector((0, 0, 0.002))
            larg = P['aba_gola'] * (1 + 0.45 * frente)
            pf, d = raio_pescoco(corpo, a, z_base(P, a))
            fim = pf + d * (P['folga_pescoco'] + 0.010 + P['abre_aba']) - Vector((0, 0, 0.004 + 0.024 * frente))
            if frente > 0: fim = fim + Vector((lado * 0.022 * frente, 0, 0))
            meio = dobra + d * 0.006 - Vector((0, 0, 0.010))
            q = dobra * (1 - t) ** 2 + meio * 2 * t * (1 - t) + fim * t * t
            if k == 0: q.x = 0.004 + 0.018 * t * t
            if k == m - 1: q.x = -(0.004 + 0.018 * t * t)
            lin.append(bm.verts.new(q))
        linhas.append(lin)
    for a_, b_ in zip(linhas[:-1], linhas[1:]):
        for k in range(m - 1):
            bm.faces.new((a_[k], a_[k + 1], b_[k + 1], b_[k]))
    for k in range(m - 1):
        try: bm.faces.new((ordem[k + 1], ordem[k], linhas[0][k], linhas[0][k + 1]))
        except ValueError: pass
    # 5) a aba nunca fica por dentro do pé/ombro: mín. 2,5 mm por fora
    bm.normal_update()
    aba = set(v for l in linhas[1:] for v in l)
    tmp = bmesh.new(); mapa = {}
    for f in bm.faces:
        if any(v in aba or v in set(linhas[0]) for v in f.verts): continue
        vs = []
        for v in f.verts:
            if v not in mapa: mapa[v] = tmp.verts.new(v.co)
            vs.append(mapa[v])
        try: tmp.faces.new(vs)
        except ValueError: pass
    tmp.normal_update(); b2 = BVHTree.FromBMesh(tmp)
    def empurra():
        for v in aba:
            h = b2.find_nearest(v.co)
            if h[0] is None: continue
            fora = Vector((v.co.x, v.co.y - C_PESCOCO.y, 0)).normalized()
            nn = h[1] if h[1].dot(fora) > 0 else -h[1]
            if (v.co - h[0]).dot(nn) < P.get('folga_aba', 0.003): v.co = h[0] + nn * P.get('folga_aba', 0.003)
    # empurra e alisa ao longo de cada fileira (sem serrilhado), 4 vezes
    for _ in range(4):
        empurra()
        for lin in linhas[1:]:
            cs = [v.co.copy() for v in lin]
            for k in range(2, len(lin) - 2):
                lin[k].co = cs[k] * 0.5 + (cs[k - 1] + cs[k + 1]) * 0.25
    empurra()
    if P.get('alisar_aba'):      # 29/10 (polo): borda da aba sem dente de serra — alisa forte ao longo de cada fileira
        for _ in range(P['alisar_aba']):
            for lin in linhas[2:]:
                cs = [v.co.copy() for v in lin]
                for k in range(3, len(lin) - 3):
                    lin[k].co = (cs[k - 2] + cs[k - 1] * 2 + cs[k] * 2 + cs[k + 1] * 2 + cs[k + 2]) / 8
            empurra()
    tmp.free()
    return linhas[-1]


def barra_manga(bm, P, esp=0.0035, fundo=0.022, punho=0.012, fora=0.0016):
    """Barra da manga como na foto (29/10): punho virado para fora ('punho' de altura, 'fora' acima do tecido, com o degrau
    de costura), borda arredondada de 'esp' na boca (meia-volta) e bainha voltando 'fundo' para dentro. Cada ponto é
    calculado pelo eixo do braço e pelo ângulo da boca, então a barra sai reta e igual nos dois braços."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    for lado in (1, -1):
        S, ax, L = eixo_braco(lado); s_fim = P['manga'] * L
        lacos = [l for l in lacos_borda(bm) if all(v.co.x * lado > 0.17 for v in l)]
        lacos = [l for l in lacos if abs(np.mean([(np.array(v.co) - S) @ ax for v in l]) - s_fim) < 0.006]
        if not lacos: print('sem boca da manga', lado); continue
        laco = max(lacos, key=len)
        e1, e2 = _base_braco(ax)
        def info(v):
            p = np.array(v.co); s = (p - S) @ ax; d = p - (S + ax * s); r = np.linalg.norm(d); return d / r, r
        laco.sort(key=lambda v: np.arctan2(info(v)[0] @ e2, info(v)[0] @ e1))
        dr = [info(v) for v in laco]; n = len(laco)
        def anel(s, dr_add):
            return [bm.verts.new(Vector(S + ax * s + d * (r + dr_add))) for d, r in dr]
        sc = s_fim - esp / 2                                   # centro da meia-volta
        fileiras = [anel(s_fim - punho, -0.0002), anel(s_fim - punho, fora), anel(sc, fora)]
        for phi in (np.pi / 4, np.pi / 2, 3 * np.pi / 4, np.pi):
            fileiras.append([bm.verts.new(Vector(S + ax * (sc + esp / 2 * np.sin(phi)) + d * (r + fora - esp / 2 + esp / 2 * np.cos(phi))))
                             for d, r in dr])
        fileiras += [anel(s_fim - fundo * 0.5, fora - esp), anel(s_fim - fundo, fora - esp)]
        for a, b in zip(fileiras[:-1], fileiras[1:]):
            for i in range(n):
                j = (i + 1) % n
                try: f = bm.faces.new((a[i], a[j], b[j], b[i])); f[lay] = 11
                except ValueError: pass
        for i in range(n):                                     # degrau de costura do punho: aresta dura
            e = bm.edges.get((fileiras[1][i], fileiras[1][(i + 1) % n]))
            if e: e.smooth = False


def barra_horizontal(bm, laco, esp=0.003, fundo=0.020, tag=10):
    """Barra de camisa/calça como a da manga (29/10): borda arredondada de 'esp' na beira (meia-volta em 4 fileiras) e a
    bainha subindo 'fundo' por dentro, a 'esp' do tecido. A direção 'para fora' é a normal do tecido deitada (sem z), então
    a beira fica reta na altura da barra e com a mesma espessura em volta toda."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    bm.normal_update()
    n = len(laco)
    fechado = any(e.other_vert(laco[0]) == laco[-1] for e in laco[0].link_edges)
    def fora(i):
        v = laco[i]; nn = Vector()
        for f in v.link_faces: nn += f.normal
        nn.z = 0
        return nn.normalized() if nn.length > 1e-9 else Vector((v.co.x, v.co.y - 0.03, 0)).normalized()
    F = [fora(i) for i in range(n)]
    for _ in range(2): F = [(F[i - 1] + F[i] * 2 + F[(i + 1) % n]).normalized() for i in range(n)]
    base = [v.co.copy() for v in laco]
    fileiras = [laco]
    for phi in (np.pi / 4, np.pi / 2, 3 * np.pi / 4, np.pi):
        fileiras.append([bm.verts.new(base[i] - F[i] * (esp / 2 - esp / 2 * np.cos(phi)) + Vector((0, 0, -esp / 2 * np.sin(phi) + esp / 2 * (1 - np.cos(phi)) * 0)))
                         for i in range(n)])
    for f_ in (0.5, 1.0):
        fileiras.append([bm.verts.new(base[i] - F[i] * esp + Vector((0, 0, fundo * f_))) for i in range(n)])
    for a, b in zip(fileiras[:-1], fileiras[1:]):
        for i in range(n if fechado else n - 1):
            j = (i + 1) % n
            try: f = bm.faces.new((a[i], a[j], b[j], b[i])); f[lay] = tag
            except ValueError: pass
