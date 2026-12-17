# 30/10/2026 — peças JEANS femininas infantis do AliExpress (itens 9, 14 e 15). Arquivo SÓ destas peças: os módulos
# compartilhados (camisa, calca, jeans, bermuda, shorts, detalhes, texturas) são só importados, nunca editados.
#   9  — calça jeans flare (boca de sino): justa até o joelho e abrindo até a barra; cós de elástico franzido; bolsos da
#        frente curvos e braguilha falsa pespontada; costura em relevo no meio da frente de cada perna; fenda na frente da
#        barra com 2 pérolas; renda branca de flores com borda em arcos por dentro da barra (aparece abaixo dela e na fenda).
#   14 — short jeans de cós de elástico com botão e passantes; bolsos grandes aplicados na frente com abertura inclinada;
#        pala atrás; bordado de margaridas + "FLOWER" no bolso esquerdo; barra desfiada (azul) ou dobrada (preto).
#   15 — short jeans clochard: cós alto franzido (babado em cima), 2 botões de pressão, bolsos inclinados, barra virada;
#        aplique de laços de organza (principal) ou de florzinhas com pérola + lacinho (variação).
# Base: calça aprovada (calca.base: LT1 + calça social do Genies) + frente da virilha lisa (regra do jogo infantil).
# Cortes por campo escalar G(p) (G < 0 sai): a aresta que cruza G = 0 é dividida no ponto exato — borda lisa.
import bpy, bmesh, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import camisa, calca, jeans, bermuda, shorts
import detalhes as dt
from camisa import lacos_borda, corpo_bvh
from calca import PERNA


def suave(t):
    t = min(1.0, max(0.0, t)); return t * t * (3 - 2 * t)


def corpo_min(bm, folga, zmax=0.9):
    corpo = corpo_bvh(); bm.normal_update(); n = 0
    for v in bm.verts:
        if v.co.z > zmax: continue
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < folga: v.co = h[0] + h[1] * folga; n += 1
    return n


# ------------------------------------------------------------------ corte pelo campo G (borda exata em G = 0)
def refinar(bm, G, perto=0.012, voltas=2, minimo=0.004):
    for _ in range(voltas):
        ed = [e for e in bm.edges if min(abs(G(v.co)) for v in e.verts) < perto and e.calc_length() > minimo]
        if not ed: break
        bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])


def cortar(bm, G):
    vals = {v: G(v.co) for v in bm.verts}
    EPS = 1e-7
    for passo in range(4):
        novos = set(v for v in bm.verts if abs(vals[v]) <= EPS)
        for e in list(bm.edges):
            a, b = e.verts; ga, gb = vals[a], vals[b]
            if not ((ga < -EPS and gb > EPS) or (ga > EPS and gb < -EPS)): continue
            t = ga / (ga - gb)
            if t < 0.06:   a.co = a.co.lerp(b.co, t); vals[a] = 0.0; novos.add(a); continue
            if t > 0.94:   b.co = a.co.lerp(b.co, t); vals[b] = 0.0; novos.add(b); continue
            ne, nv = bmesh.utils.edge_split(e, a, t)
            vals[nv] = 0.0; novos.add(nv)
        for f in list(bm.faces):
            vs = [v for v in f.verts if v in novos]
            if len(vs) == 2 and not any(e.other_vert(vs[0]) == vs[1] for e in vs[0].link_edges):
                try: bmesh.ops.connect_verts(bm, verts=vs)
                except Exception: pass
        mistas = [f for f in bm.faces if min(vals[v] for v in f.verts) < -EPS and max(vals[v] for v in f.verts) > EPS]
        if not mistas: break
        bmesh.ops.triangulate(bm, faces=mistas)
    fora = [f for f in bm.faces if min(vals[v] for v in f.verts) < -EPS
            or (max(vals[v] for v in f.verts) <= EPS and G(f.calc_center_median()) < 0)]
    bmesh.ops.delete(bm, geom=fora, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.0006)


def alisar_borda(bm, sup, voltas=6, filtro=None):
    """Borda aberta sem serrilhado: média ao longo do laço e de volta na superfície original (BVH 'sup')."""
    for l in lacos_borda(bm):
        if filtro and not filtro(l): continue
        n = len(l)
        for _ in range(voltas):
            cs = [v.co.copy() for v in l]
            for i in range(n):
                c = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
                h = sup.find_nearest(c); l[i].co = h[0] if h[0] is not None else c


def relaxar_perto_borda(bm, sup, dist=0.012, voltas=4, zmax=9.0):
    """Malha regular junto da borda (sem triângulo fino): Laplaciano nos vértices de dentro, de volta na superfície."""
    from mathutils.kdtree import KDTree
    bd = [v for v in bm.verts if v.is_boundary and v.co.z < zmax]
    kd = KDTree(len(bd)); [kd.insert(v.co, i) for i, v in enumerate(bd)]; kd.balance()
    vs = [v for v in bm.verts if not v.is_boundary and v.co.z < zmax and kd.find(v.co)[2] < dist]
    for _ in range(voltas):
        nv = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5) for v in vs}
        for v, c in nv.items():
            h = sup.find_nearest(c); v.co = h[0] if h[0] is not None else c


def subdividir_abaixo(bm, z, minimo=0.007):
    """Malha mais fina na perna de baixo (a boca larga esticava as faces: silhueta facetada)."""
    ed = [e for e in bm.edges if all(v.co.z < z for v in e.verts) and e.calc_length() > minimo]
    bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])


# ------------------------------------------------------------------ ângulo em volta da perna (0 = frente, + = lado de fora)
def phi_perna(co, lado):
    c = PERNA[lado]
    return np.arctan2((co.x - c[0]) * lado, -(co.y - c[1]))


def dir_perna(phi, lado):
    return Vector((lado * np.sin(phi), -np.cos(phi), 0.0))


# ================================================================== 9 — calça flare
FLARE = dict(z_cos=0.835, folga=0.005, z_coxa=0.50, z_barra=0.090, r_coxa=0.030, r_barra=0.030, vao_entre_pernas=0.004,
             z_joelho=0.440, folga_coxa=0.010, folga_joelho=0.007, r_boca=0.090,
             cos=0.034, renda=0.040, fenda=0.050, fenda_larg=0.013, R_fenda=0.060, n_arcos=18)


def flare(bm, P):
    """Do joelho para baixo a perna abre até 'r_boca' na barra (curva suave); nunca mais justa que pele + folga."""
    corpo = corpo_bvh(); zj, zb = P['z_joelho'], P['z_barra']
    cache = {}
    def pele(lado, phi, z):
        k = (lado, round(phi, 2), round(z, 3))
        if k not in cache:
            c = Vector((*PERNA[lado], z)); d = dir_perna(phi, lado)
            h = corpo.ray_cast(c, d, 0.15)
            cache[k] = (h[0] - c).dot(d) if h[0] is not None else 0.03
        return cache[k]
    for v in bm.verts:
        z = v.co.z
        if z > zj + 0.05: continue
        lado = 1 if v.co.x > 0 else -1; c = Vector((*PERNA[lado], z))
        d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        if r < 1e-6: continue
        d /= r; phi = phi_perna(v.co, lado)
        rk = pele(lado, phi, zj) + P['folga_joelho']
        t = max(0.0, (zj - z) / (zj - zb)); t = min(1.0, t)
        alvo = rk + (P['r_boca'] - rk) * (t ** 0.9)
        piso = pele(lado, phi, max(z, zb + 0.01)) + P['folga_joelho']
        kk = 0.008; hh = max(kk - abs(alvo - piso), 0.0) / kk
        alvo = max(alvo, piso) + hh * hh * kk / 4                       # máximo suave (sem quina na panturrilha)
        if z > zj:
            w = 1 - suave((z - zj) / 0.05); alvo = r + (alvo - r) * w
        v.co = c + d * alvo
    for _ in range(4):                                   # alisa (sem bordas), sem entrar na pele
        novos = {}
        for v in bm.verts:
            if v.is_boundary or v.co.z > zj + 0.05: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.5 + sum(viz, Vector()) / len(viz) * 0.5
        for v, c in novos.items(): v.co = c


def V_fenda(phi, P):
    """Quanto a renda sobe na fenda (cobre a fenda por dentro com folga)."""
    s = abs(phi) * P['R_fenda']; wb = P['fenda_larg'] / 2
    return P['fenda'] * (1 - suave((s - wb - 0.004) / 0.010))


def G_barra(P, k=0.004):
    """Campo do corte da barra: jeans fica onde G > 0 — acima da barra e fora da fenda (fenda estreita, mais aberta embaixo,
    topo redondo; cantos de baixo arredondados pelo mínimo suave: a borda é uma curva lisa só, sem quina)."""
    zden = P['z_barra'] + P['renda']; f = P['fenda']; wb = P['fenda_larg'] / 2; wt = wb * 0.55
    def G(co):
        lado = 1 if co.x > 0 else -1
        s = abs(phi_perna(co, lado)) * P['R_fenda']; dz = co.z - zden
        if dz < f - wt:
            t = min(1.0, max(0.0, dz / (f - wt))); dn = s - (wb + (wt - wb) * t)
        else:
            dn = np.hypot(s, dz - (f - wt)) - wt
        h = max(k - abs(dz - dn), 0.0) / k
        return min(dz, dn) - h * h * k / 4
    return G


def renda(bm, guia, P, lay, tag=6):
    """Renda das barras (uma por perna): faixa da borda em arcos (z_barra) até 1,2 cm acima do corte do jeans (sobe junto
    na fenda), 3,5 mm por dentro da superfície da perna (guia) — aparece abaixo do jeans e dentro da fenda. Atributos para a
    pintura: aj_u = fase dos arcos (1 por arco), aj_v = altura (m) acima da borda em arcos."""
    zb = P['z_barra']; zden = zb + P['renda']; nS = P['n_arcos']; N = nS * 12; L = 16
    lu = bm.verts.layers.float.get('aj_u') or bm.verts.layers.float.new('aj_u')
    lv = bm.verts.layers.float.get('aj_v') or bm.verts.layers.float.new('aj_v')
    for lado in (1, -1):
        phis = [(-np.pi + 2 * np.pi * k / N) for k in range(N)]
        def zbot(phi):
            u = 2 * ((phi / (2 * np.pi) * nS + 0.5) % 1.0) - 1
            return zb + 0.0055 * (1 - np.sqrt(max(0.0, 1 - u * u)))
        rows = []
        for j in range(L + 1):
            t = j / L; row = []
            for k, phi in enumerate(phis):
                z0 = zbot(phi); z1 = zden + V_fenda(phi, P) + 0.012
                z = z0 + (z1 - z0) * t
                c = Vector((*PERNA[lado], z)); d = dir_perna(phi, lado)
                h = guia.ray_cast(c, d, 0.2)
                r = ((h[0] - c).dot(d) if h[0] is not None else 0.06) - 0.0035
                v = bm.verts.new(c + d * r); v[lu] = phi / (2 * np.pi) * nS; v[lv] = z - z0
                row.append(v)
            rows.append(row)
        # beira de baixo com espessura (dobra de 1,2 mm para dentro)
        beira = []
        for k, phi in enumerate(phis):
            p = rows[0][k].co; d = dir_perna(phi, lado)
            v = bm.verts.new(p - d * 0.0012 + Vector((0, 0, 0.003))); v[lu] = rows[0][k][lu]; v[lv] = 0.0
            beira.append(v)
        for a_, b_ in zip([beira] + rows[:-1], rows):
            for k in range(N):
                kk = (k + 1) % N
                try: f = bm.faces.new((a_[k], a_[kk], b_[kk], b_[k])); f[lay] = tag
                except ValueError: pass
        for k in range(N):
            e = bm.edges.get((rows[0][k], rows[0][(k + 1) % N]))
            if e: e.smooth = False


def perolas(bm, P, lay, tag=12, raio=0.0056):
    alvo = jeans._so_tags(bm, {0})
    zden = P['z_barra'] + P['renda']
    for lado in (1, -1):
        for dz in (P['fenda'] + 0.011, P['fenda'] + 0.040):
            z = zden + dz; c = Vector((*PERNA[lado], z)); d = dir_perna(0.0, lado)
            h = alvo.ray_cast(c + d * 0.2, -d, 0.2)
            if h[0] is None: continue
            n = h[1] if h[1].dot(d) > 0 else -h[1]
            r = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=raio,
                                          matrix=Matrix.Translation(h[0] + n * (raio - 0.0006)))
            fs = {f for v in r['verts'] for f in v.link_faces}
            for f in fs: f[lay] = tag; f.smooth = True


def bolsos_tras(bm, P, x0=0.024, x1=0.098, z0=None, z1=None, tag=5):
    z1 = z1 or P['z_cos'] - 0.072; z0 = z0 or z1 - 0.098
    so0 = jeans._so_tags(bm, {0})
    for a, b in ((x0, x1), (-x1, -x0)):
        O, D = dt.frente(a, b, z0, z1, 12, 14, y0=0.4)
        D = [[Vector((0, -1, 0))] * len(col) for col in O]
        for i, col in enumerate(O):
            bico = 1 - abs(2 * i / (len(O) - 1) - 1); col[0].z = z0 - 0.010 * bico
        dt.grade(bm, so0, O, D, eleva=0.0012, tag=tag)


def calca_flare(P=FLARE):
    bm = calca.base(P)
    subdividir_abaixo(bm, P['z_joelho'] + 0.06)
    jeans.apertar(bm, folga_coxa=P['folga_coxa'], folga_joelho=P['folga_joelho'], folga_barra=0.06, z_ini=0.68)
    flare(bm, P)
    bermuda.separar_pernas(bm, folga=0.004)
    jeans.achatar_virilha(bm)
    print('  volume da virilha', round(jeans.volume_virilha(bm) * 1000, 1), 'mm')
    print('  corpo_min:', corpo_min(bm, 0.004))
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    shorts.cos_elastico(bm, P, lay)
    # barra: o jeans termina na altura da renda e sobe em V na fenda da frente; dobra para dentro
    guia = BVHTree.FromBMesh(bm)
    G = G_barra(P)
    refinar(bm, G, perto=0.008, voltas=3, minimo=0.0025)
    cortar(bm, G)
    alisar_borda(bm, guia, voltas=8, filtro=lambda l: sum(v.co.z for v in l) / len(l) < 0.5)
    relaxar_perto_borda(bm, guia, dist=0.010, voltas=4, zmax=0.5)
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) > 0.5: continue
        camisa.bainha(bm, l, comp=0.008, esp=0.0025)
    bolsos_tras(bm, P)
    perolas(bm, P, lay)
    renda(bm, guia, P, lay)
    corpo_min(bm, 0.0015)                                # dobra de dentro do cós encostava na pele das costas
    attr_frente(bm, P)
    return bm


def attr_frente(bm, P, zmax=0.72):
    """aj_fr = distância (m, pelo contorno) até a linha do meio da frente de cada perna (costura em relevo)."""
    lf = bm.verts.layers.float.get('aj_fr') or bm.verts.layers.float.new('aj_fr')
    for v in bm.verts:
        if v.co.z > zmax: v[lf] = 1.0; continue
        lado = 1 if v.co.x > 0 else -1; c = PERNA[lado]
        r = np.hypot(v.co.x - c[0], v.co.y - c[1]); v[lf] = phi_perna(v.co, lado) * r


# ------------------------------------------------------------------ conferências
def conferir(o, folga_min=0.002):
    """Medidas: vértices dentro do corpo / a menos de folga_min; pernas cruzando o meio (x do lado errado)."""
    corpo = corpo_bvh(); me = o.data
    pts = [o.matrix_world @ v.co for v in me.vertices]
    dentro = 0; perto = 0; dmin = 1.0
    for p in pts:
        if p.z > 0.95: continue
        h = corpo.find_nearest(p)
        if h[0] is None: continue
        d = (p - h[0]).dot(h[1]); dmin = min(dmin, d)
        if d < 0: dentro += 1
        elif d < folga_min: perto += 1
    print(f'  {o.name}: {len(me.vertices)} vért, {len(me.polygons)} faces | dentro do corpo {dentro} | < {folga_min*1000:.0f} mm {perto} | mín {dmin*1000:.1f} mm')
    return dentro, perto, dmin


def previa_tags(o, cores, base='#5B76A3'):
    """Material de prévia (viewport) só com a cor de cada peça (tag) — para conferir a forma antes de assar."""
    import texturas as tx
    m = bpy.data.materials.get('prev_' + o.name) or bpy.data.materials.new('prev_' + o.name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear(); A = tx.N(nt)
    out = A.n('ShaderNodeOutputMaterial'); b = A.n('ShaderNodeBsdfPrincipled'); A.l(b.outputs[0], out.inputs[0])
    b.inputs['Roughness'].default_value = 0.7
    tag = A.n('ShaderNodeAttribute', attribute_name='peca', attribute_type='GEOMETRY').outputs['Fac']
    cor = A.mix(0.0, tx.lin(base), tx.lin(base))
    for k, c in cores.items(): cor = A.mix(tx._cmp2(A, tag, k), cor, tx.lin(c))
    A.l(cor, b.inputs['Base Color'])
    m.use_backface_culling = False
    o.data.materials.clear(); o.data.materials.append(m)


# ================================================================== pintura (injetada no material de assar do texturas.py)
def _no_cor(m):
    """Socket que entra na cor antes da variação do fio (cor_var de texturas.material_assar)."""
    for n in m.node_tree.nodes:
        if n.type == 'MIX' and n.data_type == 'RGBA' and n.blend_type == 'MULTIPLY' and n.inputs[0].default_value == 1.0:
            lk = n.inputs[6].links
            if lk: return n, lk[0].from_socket
    raise RuntimeError('cor_var não achado')


def eh(A, tag, *ks):
    r = A._val(0.0)
    for k in ks:
        no = A.nt.nodes.new('ShaderNodeMath'); no.operation = 'COMPARE'; A.l(tag, no.inputs[0])
        no.inputs[1].default_value = float(k); no.inputs[2].default_value = 0.1
        r = A.math('MAXIMUM', r, no.outputs[0])
    return r


def _faixa(A, v, a, b):
    return A.math('MULTIPLY', A.math('GREATER_THAN', v, a), A.math('LESS_THAN', v, b))


def _ruido(A, escala, detalhe=2.0, vetor=None):
    nz = A.n('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = escala; nz.inputs['Detail'].default_value = detalhe
    A.l(vetor or A.n('ShaderNodeTexCoord').outputs['Object'], nz.inputs['Vector']); return nz.outputs['Fac']


def _onda(A, ang, n):
    """Pregas irregulares do elástico: seno do ângulo com a fase torta por ruído."""
    fac = _ruido(A, 9.0)
    fase = A.math('MULTIPLY', A.math('SUBTRACT', fac, 0.5), 8.0)
    s_ = A.math('SINE', A.math('ADD', A.math('MULTIPLY', ang, float(n)), fase))
    return A.math('MULTIPLY', s_, A.math('MULTIPLY_ADD', fac, 0.8, 0.6))


def _linha_dist(A, d, off, larg=0.00045):
    return A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', d, off)), larg)


def pintar_jeans(A, X, Y, Z, tag, at, cor, J):
    """Jeans infantil: lavagem, desbotado (coxa/joelho/assento), bigodes, costuras de linha dupla (lateral, interna), bolso
    da frente curvo (opcional), braguilha em J (opcional), pala de trás (opcional), costura em relevo no meio da frente
    (opcional, atributo aj_fr). Devolve (cor, altura do relevo)."""
    ax = A.math('ABSOLUTE', X)
    frente = A.math('LESS_THAN', Y, 0.03); tras = A.math('SUBTRACT', 1.0, frente)
    tecido = eh(A, tag, *J.get('tags_tecido', (0, 3, 5, 10, 11)))
    def elipse(cx, cz, rx, rz):
        dx = A.math('DIVIDE', A.math('SUBTRACT', ax, cx), rx); dz = A.math('DIVIDE', A.math('SUBTRACT', Z, cz), rz)
        return A.math('MAXIMUM', A.math('SUBTRACT', 1.0, A.math('ADD', A.math('MULTIPLY', dx, dx), A.math('MULTIPLY', dz, dz))), 0.0)
    lv = J.get('lavagem')
    if lv:
        f = _ruido(A, lv.get('escala', 18.0), 10.0)
        lim = lv.get('limiar', 0.52)
        claro = A.math('MINIMUM', A.math('MULTIPLY', A.math('MAXIMUM', A.math('SUBTRACT', f, lim), 0.0), lv.get('forca', 2.0) / max(0.01, 1 - lim)), 1.0)
        escuro = A.math('MINIMUM', A.math('MULTIPLY', A.math('MAXIMUM', A.math('SUBTRACT', lim - 0.12, f), 0.0), 3.0), 1.0)
        cor = A.mix(A.math('MULTIPLY', escuro, tecido), cor, lv['escura'])
        cor = A.mix(A.math('MULTIPLY', claro, tecido), cor, lv['clara'])
    db = J.get('desbota')
    if db:
        m = A.math('MAXIMUM', A.math('MULTIPLY', elipse(0.062, 0.58, 0.044, 0.15), frente),
                   A.math('MULTIPLY', A.math('MULTIPLY', elipse(0.060, 0.41, 0.030, 0.075), 0.6), frente))
        m = A.math('MAXIMUM', m, A.math('MULTIPLY', elipse(0.068, 0.725, 0.055, 0.050), tras))
        m = A.math('MULTIPLY', A.math('MULTIPLY', m, A.math('MULTIPLY_ADD', _ruido(A, 40.0, 6.0), 0.8, 0.6)), db['forca'])
        cor = A.mix(A.math('MULTIPLY', A.math('MINIMUM', m, 1.0), tecido), cor, db['cor'])
        if db.get('bigodes'):
            w = A.math('SINE', A.math('MULTIPLY', A.math('ADD', Z, A.math('MULTIPLY', ax, 0.55)), 330.0))
            w = A.math('MULTIPLY', A.math('MAXIMUM', A.math('SUBTRACT', w, 0.86), 0.0), 7.0)
            w = A.math('MULTIPLY', w, A.math('MAXIMUM', A.math('SUBTRACT', _ruido(A, 70.0), 0.38), 0.0))
            reg = A.math('MULTIPLY', A.math('MULTIPLY', _faixa(A, Z, 0.655, 0.725), _faixa(A, ax, 0.020, 0.100)), frente)
            cor = A.mix(A.math('MINIMUM', A.math('MULTIPLY', A.math('MULTIPLY', w, reg), db['bigodes'] * 1.6), 0.8), cor, db['cor'])
    lin_c = A._val(0.0); rel = A._val(0.0)
    # costura lateral e interna (linha dupla)
    ang = A.math('ARCTAN2', A.math('SUBTRACT', Y, 0.03), A.math('SUBTRACT', ax, 0.061))
    perna = A.math('LESS_THAN', Z, J.get('z_perna', 0.66))
    for alvo_a in (0.0, np.pi):
        dd = A.math('MULTIPLY', A.math('ABSOLUTE', A.math('SUBTRACT', A.math('ABSOLUTE', ang), alvo_a)), 0.05)
        for off in (0.0012, 0.0050):
            lin_c = A.math('MAXIMUM', lin_c, A.math('MULTIPLY', _linha_dist(A, dd, off), perna))
        rel = A.math('SUBTRACT', rel, A.math('MULTIPLY', A.math('LESS_THAN', dd, 0.0006), perna))   # vinco da costura
    bc = J.get('bolso_curvo')            # (cx, cz, rx, rz): elipse do bolso da frente (abre no quadril)
    if bc:
        cx, cz, rx, rz = bc
        dx = A.math('DIVIDE', A.math('SUBTRACT', ax, cx), rx); dz = A.math('DIVIDE', A.math('SUBTRACT', Z, cz), rz)
        r = A.math('SQRT', A.math('ADD', A.math('MULTIPLY', dx, dx), A.math('MULTIPLY', dz, dz)))
        dentro = A.math('MULTIPLY', A.math('MULTIPLY', frente, A.math('LESS_THAN', ax, cx)), A.math('LESS_THAN', Z, J.get('z_cos_baixo', cz)))
        for f0 in (1.0 + 0.0017 / rx, 1.0 + 0.0060 / rx):
            lin_c = A.math('MAXIMUM', lin_c, A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', r, f0)), 0.00045 / rx), dentro))
        abert = A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', r, 1.0)), 0.0011 / rx), dentro)
        rel = A.math('SUBTRACT', rel, A.math('MULTIPLY', abert, 1.5))                        # a boca do bolso afunda
        cor = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', abert, 0.45), tecido), cor, (0.0, 0.0, 0.0, 1.0))
    if J.get('braguilha', True):
        z0 = J.get('z_braguilha', 0.775); zc = J.get('z_cos_baixo', 0.801)
        jx = A.math('SUBTRACT', X, -0.002)
        jdx = A.math('DIVIDE', jx, 0.026); jdz = A.math('DIVIDE', A.math('SUBTRACT', Z, z0), 0.026)
        jr = A.math('SQRT', A.math('ADD', A.math('MULTIPLY', jdx, jdx), A.math('MULTIPLY', jdz, jdz)))
        jota = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', jr, 1.0)), 0.018),
                                         A.math('MULTIPLY', A.math('LESS_THAN', Z, z0), A.math('GREATER_THAN', jx, 0.0))), frente)
        reto = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', jx, 0.026)), 0.00045),
                                         _faixa(A, Z, z0, zc)), frente)
        meio = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', X), 0.0007), _faixa(A, Z, 0.70, zc)), frente)
        lin_c = A.math('MAXIMUM', lin_c, A.math('MAXIMUM', jota, reto))
        rel = A.math('SUBTRACT', rel, meio)
        cor = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', meio, 0.30), tecido), cor, (0.0, 0.0, 0.0, 1.0))
    pl = J.get('pala')                     # (z no meio, z no lado): pala de trás em V + costura do meio de trás
    if pl:
        zm, zl = pl
        tras = A.math('GREATER_THAN', Y, 0.06)            # (Y > 0,03 pegava o lado do quadril visto de frente)
        zp = A.math('ADD', zm, A.math('MULTIPLY', A.math('MINIMUM', ax, 0.12), (zl - zm) / 0.12))
        for off in (0.0, 0.0045):
            lin_c = A.math('MAXIMUM', lin_c, A.math('MULTIPLY', _linha_dist(A, Z, A.math('ADD', zp, off)), tras))
        rel = A.math('SUBTRACT', rel, A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', Z, zp)), 0.0006), tras))
        zc = J.get('z_cos_baixo', 0.801)
        for off in (0.0012, 0.0050):
            lin_c = A.math('MAXIMUM', lin_c, A.math('MULTIPLY', A.math('MULTIPLY', _linha_dist(A, ax, off), tras), _faixa(A, Z, 0.705, zc)))
        meio_t = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', ax, 0.0006), tras), _faixa(A, Z, 0.68, zc))
        rel = A.math('SUBTRACT', rel, meio_t)
    if J.get('costura_frente'):          # 9: costura em relevo no meio da frente de cada perna, pesponto do lado de fora
        z0, z1 = J['costura_frente']
        fr = at('aj_fr'); ok = _faixa(A, Z, z0, z1)
        lin_c = A.math('MAXIMUM', lin_c, A.math('MULTIPLY', _linha_dist(A, fr, 0.0042), ok))
        sulco = A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', fr), 0.0005), ok)
        crista = A.math('MULTIPLY', A.math('MAXIMUM', A.math('SUBTRACT', 1.0, A.math('DIVIDE', A.math('ABSOLUTE', A.math('SUBTRACT', fr, 0.0019)), 0.0022)), 0.0), ok)
        rel = A.math('ADD', rel, A.math('SUBTRACT', A.math('MULTIPLY', crista, 1.6), A.math('MULTIPLY', sulco, 1.5)))
        cor = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', sulco, 0.30), tecido), cor, (0.0, 0.0, 0.0, 1.0))
        if db: cor = A.mix(A.math('MULTIPLY', crista, 0.25), cor, db['cor'])                 # crista gasta, mais clara
    traco = A.math('LESS_THAN', A.math('FRACT', A.math('DIVIDE', A.math('ADD', A.math('ADD', X, Y), Z), 0.0042)), 0.62)
    lin_c = A.math('MULTIPLY', A.math('MULTIPLY', lin_c, traco), tecido)
    cor = A.mix(lin_c, cor, J['linha'])
    rel = A.math('SUBTRACT', rel, A.math('MULTIPLY', lin_c, 0.8))
    return cor, A.math('MULTIPLY', rel, tecido)


def pintar_elastico(A, X, Y, Z, tag, cor, n=56, amp=1.4, escurece=0.22, tags=(3,)):
    """Cós de elástico franzido: pregas em pé (relevo) e sombra nos fundos das pregas."""
    ang = A.math('ARCTAN2', A.math('SUBTRACT', Y, 0.03), X)
    o = _onda(A, ang, n)
    ok = eh(A, tag, *tags)
    cor = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', A.math('MAXIMUM', A.math('MULTIPLY', o, -1.0), 0.0), escurece), ok), cor, (0.0, 0.0, 0.0, 1.0))
    return cor, A.math('MULTIPLY', A.math('MULTIPLY', o, amp), ok)


def pintar_renda(A, tag, at, cor, R, k_tag=6):
    """Renda de flores (guipir) na faixa de arcos: flor grande no meio de cada arco, florzinhas entre os arcos, cordão na
    borda dos arcos, tule de favo em cima. aj_u = fase do arco (1 por arco), aj_v = altura acima da borda (m)."""
    ok = eh(A, tag, k_tag)
    u = A.math('MULTIPLY', A.math('SUBTRACT', A.math('FRACT', at('aj_u')), 0.5), R['passo'])     # m, 0 no meio do arco
    v = at('aj_v')
    def flor(cx, cz, raio, petalas=5.0):
        dx = A.math('SUBTRACT', u, cx); dz = A.math('SUBTRACT', v, cz)
        rr = A.math('SQRT', A.math('ADD', A.math('MULTIPLY', dx, dx), A.math('MULTIPLY', dz, dz)))
        th = A.math('ARCTAN2', dz, dx)
        borda = A.math('MULTIPLY', A.math('MULTIPLY_ADD', A.math('ABSOLUTE', A.math('COSINE', A.math('MULTIPLY', th, petalas / 2))), 0.45, 0.55), raio)
        petala = A.math('LESS_THAN', rr, borda)
        miolo = A.math('LESS_THAN', rr, raio * 0.26)
        contorno = A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', rr, borda)), raio * 0.09), petala)
        return petala, miolo, contorno
    def linhas(a, b, passo):
        t = A.math('ADD', A.math('MULTIPLY', u, a), A.math('MULTIPLY', v, b))
        return A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', A.math('FRACT', A.math('DIVIDE', t, passo)), 0.5)), 0.16)
    tule = A.math('MAXIMUM', linhas(0.866, 0.5, 0.0016), linhas(-0.866, 0.5, 0.0016))
    tule = A.math('MAXIMUM', tule, linhas(0.0, 1.0, 0.0016))
    p1, m1, c1 = flor(0.0, 0.0125, R['flor'])
    pa, ma, ca = flor(R['passo'] * 0.5, 0.0215, R['flor'] * 0.55)
    pb, mb, cb = flor(-R['passo'] * 0.5, 0.0215, R['flor'] * 0.55)
    motivo = A.math('MAXIMUM', p1, A.math('MAXIMUM', pa, pb))
    miolo = A.math('MAXIMUM', m1, A.math('MAXIMUM', ma, mb))
    contorno = A.math('MAXIMUM', c1, A.math('MAXIMUM', ca, cb))
    cordao = A.math('LESS_THAN', v, 0.0020)                                      # cordão da borda dos arcos
    picos = A.math('MULTIPLY', A.math('LESS_THAN', v, 0.0032),
                   A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SINE', A.math('MULTIPLY', u, 2 * np.pi / 0.0024))), 0.35))
    galho = A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', v, A.math('MULTIPLY_ADD', A.math('ABSOLUTE', u), 0.55, 0.0045))), 0.0006),
                   A.math('LESS_THAN', A.math('ABSOLUTE', u), R['passo'] * 0.5))
    cheio = A.math('MAXIMUM', A.math('MAXIMUM', motivo, cordao), A.math('MAXIMUM', picos, galho))
    fundo = A.mix(tule, R['vao'], R['tule'])
    c = A.mix(cheio, fundo, R['cor'])
    c = A.mix(A.math('MULTIPLY', contorno, 0.55), c, R['sombra'])
    c = A.mix(A.math('MULTIPLY', miolo, 0.8), c, R.get('miolo', R['cor']))
    cor = A.mix(ok, cor, c)
    alt = A.math('MULTIPLY', A.math('SUBTRACT', A.math('ADD', cheio, A.math('MULTIPLY', tule, 0.35)), A.math('MULTIPLY', contorno, 0.5)), ok)
    return cor, alt


def _barra_crua(o, alt=0.014):
    """Barra desfiada não tem pesponto: a distância 'borda' perto da barra vira 'longe' (sem linha a 4 mm da beira)."""
    a = o.data.attributes.get('aj_h'); b = o.data.attributes.get('borda')
    if a is None or b is None: return
    h = np.zeros(len(o.data.vertices), dtype=np.float32); a.data.foreach_get('value', h)
    d = np.zeros(len(o.data.vertices), dtype=np.float32); b.data.foreach_get('value', d)
    d[h < alt] = 1.0; b.data.foreach_set('value', d)


def _montar_pintura(o, cfg, pintores):
    import texturas as tx
    if cfg.get('barra_crua'): _barra_crua(o)
    m, final, rug, met = tx.material_assar(o, cfg)
    A = tx.N(m.node_tree)
    cv, cor = _no_cor(m)
    tag = [n for n in m.node_tree.nodes if n.type == 'ATTRIBUTE' and n.attribute_name == 'peca'][0].outputs['Fac']
    bump = [n for n in m.node_tree.nodes if n.type == 'BUMP'][0]
    sep = A.n('ShaderNodeSeparateXYZ'); A.l(A.n('ShaderNodeTexCoord').outputs['Object'], sep.inputs[0])
    X, Y, Z = sep.outputs['X'], sep.outputs['Y'], sep.outputs['Z']
    cache = {}
    def at(nm):
        if nm not in cache: cache[nm] = A.n('ShaderNodeAttribute', attribute_name=nm, attribute_type='GEOMETRY').outputs['Fac']
        return cache[nm]
    lk = bump.inputs['Height'].links; alt = lk[0].from_socket if lk else A._val(0.0)
    for p in pintores:
        cor, h = p(A, X, Y, Z, tag, at, cor)
        if h is not None: alt = A.math('ADD', alt, h)
    m.node_tree.links.new(cor, cv.inputs[6]); A.l(alt, bump.inputs['Height'])
    return m, final, rug, met


def fazer(nome, cfg, pintores):
    """Como texturas.fazer, mas antes de assar aplica os pintores (cor + relevo) desta peça.
    pintor(A, X, Y, Z, tag, at, cor) -> (cor, altura)."""
    import texturas as tx
    o = bpy.data.objects[nome]
    for c in o.users_collection:
        lc = bpy.context.view_layer.layer_collection.children.get(c.name)
        if lc: lc.hide_viewport = False; lc.exclude = False
    o.hide_viewport = False; o.hide_render = False; o.hide_set(False)
    tx.uv_map1(o); tx.atributo_borda(o)
    m, final, rug, met = _montar_pintura(o, cfg, pintores)
    s = tx.assar(o, m, final, rug, met, cfg)
    alb, nor, ms = tx.gravar(o, s, cfg)
    tx.material_final(o, alb, nor, ms)
    if cfg.get('alfa'): transparencia(o, alb, s['mask'], cfg['alfa'])
    print(nome, 'ok', len(o.data.polygons), 'faces')


def transparencia(o, alb, mask, alfa):
    """Organza translúcida: o alfa do _AlbedoTransparency vira 'alfa' onde a máscara R (peças em mascara_r) acende;
    o material final usa esse alfa (mistura suave)."""
    import texturas as tx
    R = tx.RES
    a = np.array(alb.pixels[:], dtype=np.float32).reshape(R, R, 4)
    m = np.array(mask.pixels[:], dtype=np.float32).reshape(R, R, 4)[..., 0]
    a[..., 3] = 1.0 - (1.0 - alfa) * np.clip(m, 0, 1)
    alb.pixels.foreach_set(a.ravel()); alb.save()
    mt = o.data.materials[0]; nt = mt.node_tree
    b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    ti = [n for n in nt.nodes if n.type == 'TEX_IMAGE' and n.image == alb][0]
    nt.links.new(ti.outputs['Alpha'], b.inputs['Alpha'])
    try: mt.surface_render_method = 'DITHERED'
    except Exception: mt.blend_method = 'HASHED'
    print('  alfa da organza:', alfa, '| pixels translúcidos:', int((m > 0.5).sum()))


def previa(nome, cfg, pintores):
    """Material de prévia igual ao de assar (sem assar): confere cores, costuras e renda no viewport em segundos."""
    import texturas as tx
    o = bpy.data.objects[nome]
    tx.atributo_borda(o)
    m, final, rug, met = _montar_pintura(o, cfg, pintores)
    o.data.materials.clear(); o.data.materials.append(m)


# ------------------------------------------------------------------ configs (cores sRGB medidas nas fotos do anúncio)
def _lin(h):
    import texturas as tx
    return tx.lin(h)


def cfg_jeans(base, linha, extra=None, rug=None, metal=None, sem=(6, 12, 3, 7, 8)):
    """Config do texturas.material_assar (denim do Poly Haven, pesponto a 4 mm das costuras)."""
    c = dict(tecido='denim_fabric_03', tile=0.10, var=0.45, forca_trama=0.9, rugas=0.7,
             cores={0: base, 3: base, 5: base, 10: base, 11: base}, rug={0: 0.88}, linha=linha, pesponto=1.0, sem_pesponto=list(sem))
    c['cores'].update(extra or {}); c['rug'].update(rug or {}); c['metal'] = metal or {}
    return c


RENDA = dict(passo=0.0247, flor=0.0078, topo=0.052, cor=_lin('#F1ECE1'), tule=_lin('#E8E3D7'), vao=_lin('#CDC7BB'),
             sombra=_lin('#CFC8B9'), miolo=_lin('#FAF7F0'))
A9 = {
    'azul': dict(base='#5B76A3', linha='#C9A86E', clara='#8FA6C8', escura='#3F5884', desbota='#93A9C9'),
    'cinza': dict(base='#4E4D52', linha='#B8AE98', clara='#7A7A80', escura='#333236', desbota='#86868B'),
}


def pintores_a9(V, P=FLARE):
    J = dict(linha=_lin(V['linha']), lavagem=dict(clara=_lin(V['clara']), escura=_lin(V['escura']), escala=16.0, limiar=0.55, forca=1.4),
             desbota=dict(cor=_lin(V['desbota']), forca=0.9, bigodes=0.5), bolso_curvo=(0.118, P['z_cos'], 0.058, 0.074),
             braguilha=True, z_braguilha=0.768, z_cos_baixo=P['z_cos'] - P['cos'], pala=(0.765, 0.790),
             costura_frente=(P['z_barra'] + P['renda'] + P['fenda'] + 0.003, 0.705))
    pj = lambda A, X, Y, Z, tag, at, cor: pintar_jeans(A, X, Y, Z, tag, at, cor, J)
    pe = lambda A, X, Y, Z, tag, at, cor: pintar_elastico(A, X, Y, Z, tag, cor)
    pr = lambda A, X, Y, Z, tag, at, cor: pintar_renda(A, tag, at, cor, RENDA)
    return [pj, pe, pr]


def cfg_a9(V):
    return cfg_jeans(_lin(V['base']), _lin(V['linha']), extra={6: RENDA['cor'], 12: _lin('#F4F1EA')}, rug={6: 0.86, 12: 0.22})


# ================================================================== 14 — short jeans de elástico (bolsos aplicados, margaridas)
SHORT14 = dict(z_cos=0.835, folga=0.005, z_coxa=0.62, z_barra=0.082, r_coxa=0.070, r_barra=0.070, vao_entre_pernas=0.004,
               z_corte=0.598, r_short=0.086, z_a=0.705, cos=0.032, cano=0.022)


def linha_a(bm, P):
    """Perna do short em A: do quadril (z_a) até a barra o raio cresce até 'r_short' (nunca afina)."""
    za, zc = P['z_a'], P['z_corte']
    for v in bm.verts:
        z = v.co.z
        if z > za: continue
        lado = 1 if v.co.x > 0 else -1; c = Vector((*PERNA[lado], z))
        d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        if r < 1e-6: continue
        w = suave((za - z) / (za - zc + 0.02))
        alvo = r + (P['r_short'] - r) * w
        if alvo > r: v.co = c + d / r * alvo
    for _ in range(6):
        novos = {}
        for v in bm.verts:
            if v.is_boundary or v.co.z > za + 0.03: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.5 + sum(viz, Vector()) / len(viz) * 0.5
        for v, c in novos.items(): v.co = c


def base_short(P):
    bm = calca.base(P)
    linha_a(bm, P)
    bermuda.separar_pernas(bm, folga=0.004)
    jeans.achatar_virilha(bm)
    bermuda._cortar(bm, P['z_corte'])
    jeans.achatar_virilha(bm, voltas=140)
    print('  volume da virilha', round(jeans.volume_virilha(bm) * 1000, 1), 'mm')
    print('  corpo_min:', corpo_min(bm, 0.004))
    # barra nivelada e lisa
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) > 0.7: continue
        for _ in range(8):
            cs = [v.co.copy() for v in l]; n = len(l)
            for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
        for v in l: v.co.z = P['z_corte']
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    shorts.cos_elastico(bm, P, lay)
    return bm, lay


def malha_fina_barra(bm, z, faixa=0.012, minimo=0.0032, voltas=2):
    for _ in range(voltas):
        ed = [e for e in bm.edges if all(abs(v.co.z - z) < faixa for v in e.verts) and e.calc_length() > minimo]
        if not ed: break
        bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])


def desfiar(bm, P, lay, seed=5):
    """Barra desfiada (corte a fio): borda com fiapos irregulares (2–6 mm), dobra fina de 1,2 mm para dar espessura."""
    rng = np.random.default_rng(seed)
    malha_fina_barra(bm, P['z_corte'], faixa=0.010, minimo=0.0025, voltas=3)
    for l in lacos_borda(bm):
        if max(v.co.z for v in l) > P['z_corte'] + 0.012: continue      # só a barra (as bordas dos bolsos ficam)
        n = len(l); ruido = rng.random(n)
        ruido = (ruido + np.roll(ruido, 1) * 0.3) / 1.3
        for i, v in enumerate(l):
            v.co.z = P['z_corte'] - 0.0012 - 0.0050 * ruido[i] ** 1.6
        camisa.bainha(bm, l, comp=0.0035, esp=0.0010)
    lh = bm.verts.layers.float.get('aj_h') or bm.verts.layers.float.new('aj_h')
    for v in bm.verts: v[lh] = v.co.z - P['z_corte']


def dobra_barra(bm, P, lay, h=0.022, e=0.0032, tag=11):
    """Barra virada para fora (cano): a borda do short dá meia-volta para fora (raio e/2), sobe 'h' por fora e fecha com
    outra meia-volta encostando no tecido; o lado de dentro do jeans (mais claro) fica à mostra (tag 11)."""
    lh = bm.verts.layers.float.get('aj_h') or bm.verts.layers.float.new('aj_h')
    guia = jeans._so_tags(bm, {0})
    for l in lacos_borda(bm):
        if max(v.co.z for v in l) > P['z_corte'] + 0.012: continue      # só a barra (as bordas dos bolsos ficam)
        bm.normal_update(); n = len(l)
        def fora(i):
            v = l[i]; nn = Vector()
            for f in v.link_faces: nn += f.normal
            nn.z = 0
            lado = 1 if v.co.x > 0 else -1; c = Vector((*PERNA[lado], v.co.z))
            if nn.length < 1e-9 or nn.dot(v.co - c) < 0: nn = (v.co - c); nn.z = 0
            return nn.normalized()
        F = [fora(i) for i in range(n)]
        for _ in range(3): F = [(F[i - 1] + F[i] * 2 + F[(i + 1) % n]).normalized() for i in range(n)]
        base = [v.co.copy() for v in l]; Z = Vector((0, 0, 1))
        extra = []
        for i in range(n):
            lado = 1 if base[i].x > 0 else -1; m = 0.0
            for dz in np.linspace(0.001, h + 0.005, 12):
                c = Vector((PERNA[lado][0], PERNA[lado][1], base[i].z + dz))
                hh = guia.ray_cast(c, F[i], 0.2)
                if hh[0] is not None:
                    r0 = (Vector((base[i].x, base[i].y, c.z)) - c).dot(F[i])
                    m = max(m, (hh[0] - c).dot(F[i]) - r0)
            extra.append(m)
        extra = [max(extra[(i + k) % n] for k in range(-4, 5)) + 0.0010 for i in range(n)]     # dilata antes de alisar
        for _ in range(3): extra = [(extra[i - 1] + extra[i] * 2 + extra[(i + 1) % n]) / 4 for i in range(n)]
        base = [base[i] + F[i] * extra[i] for i in range(n)]
        perfil = []
        for phi in (np.pi / 4, np.pi / 2, 3 * np.pi / 4, np.pi):                       # meia-volta de baixo, para fora
            perfil.append((e / 2 * (1 - np.cos(phi)), -e / 2 * np.sin(phi)))
        for t in (0.33, 0.66):
            perfil.append((e, h * t))
        for phi in (0.0, np.pi / 4, np.pi / 2, 3 * np.pi / 4, np.pi):                 # meia-volta de cima, para dentro
            perfil.append((e / 2 + e / 2 * np.cos(phi), h + e / 2 * np.sin(phi)))
        perfil.append((0.0006, h - 0.004))
        fil = [l]
        for (dr, dz) in perfil:
            row = []
            for i in range(n):
                q = base[i] + F[i] * dr + Z * dz
                lado = 1 if base[i].x > 0 else -1
                if q.x * lado < 0.0018: q.x = 0.0018 * lado          # o cano de uma perna não passa do meio (batia no outro)
                v = bm.verts.new(q); v[lh] = dz; row.append(v)
            fil.append(row)
        for a_, b_ in zip(fil[:-1], fil[1:]):
            for i in range(n):
                j = (i + 1) % n
                try: f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = tag
                except ValueError: pass
        for i in range(n):
            e_ = bm.edges.get((l[i], l[(i + 1) % n]))
            if e_: e_.smooth = False


def bolso_aplicado(bm, P, lado, tag=5, a_in=-77.0, a_out=-6.0, a_ab=-50.0, z_lado=0.708, z_fundo=None, nu=24, nv=20):
    """Bolso grande aplicado na frente (como na foto): do lado da braguilha até a costura lateral; a boca é a reta inclinada
    que desce do cós (ângulo a_ab) até a lateral (z_lado). Grade de raios radiais (ângulo em volta do tronco)."""
    alvo = jeans._so_tags(bm, {0})
    z_top = P['z_cos'] - P['cos'] - 0.003; z_bot = z_fundo or (P['z_corte'] + 0.034)
    O, D = [], []
    for i in range(nu):
        a = a_in + (a_out - a_in) * i / (nu - 1); ar = np.radians(a)
        top = z_top if a <= a_ab else z_top + (z_lado - z_top) * (a - a_ab) / (a_out - a_ab)
        d = Vector((lado * np.cos(ar), np.sin(ar), 0))
        O.append([Vector((0.0, 0.03, z_bot + (top - z_bot) * j / (nv - 1))) + d * 0.5 for j in range(nv)])
        D.append([-d] * nv)
    if lado < 0: O.reverse(); D.reverse()
    dt.grade(bm, alvo, O, D, eleva=0.0013, tag=tag)


def short14(P=SHORT14, barra='desfiada'):
    bm, lay = base_short(P)
    for lado in (1, -1): bolso_aplicado(bm, P, lado)
    alvo = jeans._so_tags(bm, {3})
    for a in (-58, -122, 90, 128, 52):                  # passantes: 2 na frente (perto dos bolsos), 2 atrás dos lados, 1 atrás
        dt.passante(bm, alvo, a, P['z_cos'] - P['cos'] - 0.006, P['z_cos'] - 0.004, larg=0.009)
    dt.botao(bm, jeans._so_tags(bm, {3}), Vector((0.0, -0.5, P['z_cos'] - P['cos'] / 2)), Vector((0, 1, 0)), raio=0.0068, alto=0.0030, tag=7)
    if barra == 'desfiada': desfiar(bm, P, lay)
    else: dobra_barra(bm, P, lay, h=P['cano'])
    corpo_min(bm, 0.0015)
    return bm


# ================================================================== 15 — short clochard (cós alto franzido, laços / flores)
SHORT15 = dict(SHORT14, cos=0.044, babado=0.019, abre_babado=0.0045, z_corte=0.604, r_short=0.084, cano=0.017)


def babado(bm, P, lay, tag=3, n_ondas=46, por_onda=8):
    """Babado do clochard: ilha que nasce 3 mm abaixo da beira do cós (entre o pano de fora e a dobra de dentro), sobe
    P['babado'] ondulado (franzido: 'por_onda' pontos por onda, sem serrilhado), beira redonda e volta por dentro.
    Nunca passa da LB1 - 3 mm (regra do Genies para peça de baixo)."""
    l = max((l for l in lacos_borda(bm) if sum(v.co.z for v in l) / len(l) > 0.78), key=len)
    pts = [v.co.copy() for v in l]; n0 = len(pts)
    seg = [(pts[(k + 1) % n0] - pts[k]).length for k in range(n0)]; tot = sum(seg)
    M = n_ondas * por_onda; base = []; k = 0; acc = 0.0
    for m in range(M):                                   # reamostra o laço por comprimento (pontos iguais)
        alvo = tot * m / M
        while acc + seg[k] < alvo: acc += seg[k]; k = (k + 1) % n0
        t = (alvo - acc) / seg[k] if seg[k] > 1e-9 else 0.0
        base.append(pts[k].lerp(pts[(k + 1) % n0], t))
    n = M; C = Vector((0.0, 0.03, 0.0))
    F = [Vector((b.x - C.x, b.y - C.y, 0)).normalized() for b in base]
    for _ in range(3): F = [(F[i - 1] + F[i] * 2 + F[(i + 1) % n]).normalized() for i in range(n)]
    H = P['babado']; esp = 0.0020; Z = Vector((0, 0, 1))
    fase = [2 * np.pi * m / por_onda for m in range(n)]
    def pt(i, t, dentro=0.0, sobe=0.0):
        onda = np.sin(fase[i]) * t
        return base[i] - F[i] * 0.0012 + Z * (-0.003 + (H + 0.003) * t + sobe + 0.0016 * onda) + F[i] * (P['abre_babado'] * t * t + 0.0016 * onda - dentro)
    fil = []
    for t in (0.0, 0.25, 0.5, 0.75, 1.0):
        fil.append([bm.verts.new(pt(i, t)) for i in range(n)])
    for phi in (np.pi / 3, 2 * np.pi / 3, np.pi):
        fil.append([bm.verts.new(pt(i, 1.0, esp / 2 * (1 - np.cos(phi)), esp / 2 * np.sin(phi))) for i in range(n)])
    for t in (0.6, 0.2, 0.0):
        fil.append([bm.verts.new(pt(i, t, esp)) for i in range(n)])
    for a_, b_ in zip(fil[:-1], fil[1:]):
        for i in range(n):
            j = (i + 1) % n
            try: f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = tag
            except ValueError: pass
    dentro_lb1(bm, [v for row in fil for v in row])


def dentro_lb1(bm, verts, folga=0.003):
    """Raio (visto de cima, do eixo do tronco) nunca passa do raio da LB1 - folga na mesma direção e altura (o 'ponto
    mais perto' da LB1 tinha normal torta nas costas e puxava o babado para dentro à toa)."""
    lb1 = camisa.bvh_de('LB1_guide'); corpo = corpo_bvh(); n = 0; C = Vector((0.0, 0.03, 0.0))
    for v in verts:
        c = Vector((C.x, C.y, v.co.z)); d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        if r < 1e-6: continue
        d /= r; h = lb1.ray_cast(c + d * 0.4, -d, 0.4)
        if h[0] is None: continue
        rl = (h[0] - c).dot(d)
        if r > rl - folga: v.co = c + d * (rl - folga); n += 1
        hc = corpo.find_nearest(v.co)
        if hc[0] is not None and (v.co - hc[0]).dot(hc[1]) < 0.0015: v.co = hc[0] + hc[1] * 0.0015
    print('  babado: vértices trazidos para dentro da LB1:', n)


def _frame(alvo, p_ray, d_ray, rot=0.0):
    h = alvo.ray_cast(p_ray, d_ray, 1.0)
    if h[0] is None: return None
    p = h[0]; n = h[1] if h[1].dot(d_ray) < 0 else -h[1]
    x = Vector((0, 0, 1)).cross(n).normalized(); y = n.cross(x)
    c, s = np.cos(rot), np.sin(rot)
    return p, n, x * c + y * s, y * c - x * s


def _loft(bm, P0, n, x, y, centros, hs, ds, tag, nv=14, tampa=True):
    """Fita estufada (laço): anéis ao longo de uma linha no plano (x, y) do tecido; meia altura hs, profundidade ds (a
    face de trás fica sobre o tecido, a da frente estufa até 2d)."""
    lay = bm.faces.layers.int.get('peca'); aneis = []
    for k, (c, h, d) in enumerate(zip(centros, hs, ds)):
        a = centros[max(0, k - 1)]; b = centros[min(len(centros) - 1, k + 1)]
        tg = Vector((b[0] - a[0], b[1] - a[1])); tg = tg.normalized() if tg.length > 1e-9 else Vector((1, 0))
        nperp = Vector((-tg.y, tg.x))
        anel = []
        for j in range(nv):
            v_ = 2 * np.pi * j / nv
            lx = c[0] + nperp.x * h * np.sin(v_); ly = c[1] + nperp.y * h * np.sin(v_); lz = d * (1 + np.cos(v_))
            anel.append(bm.verts.new(P0 + x * lx + y * ly + n * lz))
        aneis.append(anel)
    fs = []
    for a_, b_ in zip(aneis[:-1], aneis[1:]):
        for j in range(nv):
            jj = (j + 1) % nv
            fs.append(bm.faces.new((a_[j], a_[jj], b_[jj], b_[j])))
    if tampa:
        for anel, rev in ((aneis[0], True), (aneis[-1], False)):
            cen = bm.verts.new(sum((v.co for v in anel), Vector()) / nv)
            for j in range(nv):
                jj = (j + 1) % nv
                fs.append(bm.faces.new((anel[jj], anel[j], cen) if rev else (anel[j], anel[jj], cen)))
    for f in fs: f[lay] = tag; f.smooth = True
    return fs


def _elipsoide(bm, c, eixos, raios, tag, u=14, v=9):
    M = Matrix((eixos[0] * raios[0], eixos[1] * raios[1], eixos[2] * raios[2])).transposed().to_4x4()
    M.translation = c
    r = bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=1.0, matrix=M)
    lay = bm.faces.layers.int.get('peca'); fs = {f for vv in r['verts'] for f in vv.link_faces}
    for f in fs: f[lay] = tag; f.smooth = True
    return r['verts']


def _fita(bm, P0, n, x, y, pontos, larguras, tag, nw=6, fechar=False, rabo=0.0):
    """Fita fina (organza) ao longo de 'pontos' (lx, ly, lz no plano do tecido), largura 'larguras' na direção y do laço.
    rabo > 0: ponta em V (as beiradas passam do meio) — ponta de cauda cortada 'rabo de peixe'."""
    lay = bm.faces.layers.int.get('peca'); fil = []
    N = len(pontos); ant = Vector((0, 1))
    for k, ((lx, ly, lz), w) in enumerate(zip(pontos, larguras)):
        a = pontos[max(0, k - 1)]; b = pontos[min(N - 1, k + 1)]
        t = Vector((b[0] - a[0], b[1] - a[1]))
        lat = Vector((-t.y, t.x)).normalized() if t.length > 1e-9 else Vector((0, 1))
        if lat.dot(ant) < 0: lat = -lat
        ant = lat
        row = []
        for j in range(nw + 1):
            s = -1 + 2 * j / nw
            ex = t.normalized() * (rabo * abs(s)) if (rabo and k == N - 1 and t.length > 1e-9) else Vector((0, 0))
            px = lx + lat.x * w / 2 * s + ex.x; py = ly + lat.y * w / 2 * s + ex.y
            row.append(bm.verts.new(P0 + x * px + y * py + n * lz))
        fil.append(row)
    pares = list(zip(fil[:-1], fil[1:])) + ([(fil[-1], fil[0])] if fechar else [])
    fs = []
    for a_, b_ in pares:
        for j in range(nw):
            try: fs.append(bm.faces.new((a_[j], a_[j + 1], b_[j + 1], b_[j])))
            except ValueError: pass
    for f in fs: f[lay] = tag; f.smooth = True
    return fs


def laco(bm, alvo, p_ray, d_ray, larg=0.072, alto=0.040, rot=0.0, tag=13, nt=36, caudas=True):
    """Laço de organza como na foto: cada asa é uma alça de fita fina (vai pela frente até a ponta e volta por trás até
    o nó), estreita no nó e larga na ponta, um pouco para cima; nó de fita enrolada e 2 caudas com ponta em V."""
    fr = _frame(alvo, p_ray, d_ray, rot)
    if fr is None: return []
    p, n, x, y = fr; P0 = p; antes = set(bm.verts)
    L = larg / 2; W = alto * 0.92; d = alto * 0.16; d0 = d + 0.0010
    for s in (1, -1):
        pts, ws = [], []
        for k in range(nt):
            t = 2 * np.pi * k / nt; u = (1 - np.cos(t)) / 2          # 0 no nó, 1 na ponta
            pts.append((s * (0.005 + (L - 0.005) * u), 0.007 * u * u, d0 + d * np.sin(t) * (0.6 + 0.4 * u)))
            ws.append(W * (0.30 + 0.70 * u ** 0.55))
        _fita(bm, P0, n, x, y, pts, ws, tag, nw=8, fechar=True)
    # nó: fita enrolada (anel achatado)
    nos = []
    lay = bm.faces.layers.int.get('peca')
    # anel em volta do eixo y (largura do nó na vertical)
    for k in range(16):
        t = 2 * np.pi * k / 16
        cx = 0.0060 * np.cos(t); cz = d0 + 0.0040 + 0.0040 * np.sin(t)
        nos.append([bm.verts.new(P0 + x * cx + y * (alto * 0.16 * sgn) + n * cz) for sgn in (-1, 0, 1)])
    for k in range(16):
        a_, b_ = nos[k], nos[(k + 1) % 16]
        for j in range(2):
            f = bm.faces.new((a_[j], a_[j + 1], b_[j + 1], b_[j])); f[lay] = tag; f.smooth = True
    if caudas:
        for s in (1, -1):
            pts, ws = [], []
            for k in range(10):
                u = k / 9
                pts.append((s * (0.002 + 0.014 * u + 0.0025 * np.sin(u * 4)), -0.003 - alto * 0.75 * u, d0 + 0.0030 * (1 - u) + 0.0004))
                ws.append(alto * 0.30 * (1 - 0.1 * u))
            _fita(bm, P0, n, x, y, pts, ws, tag, nw=6, rabo=0.006)
    return [v for v in bm.verts if v not in antes]


def flor(bm, alvo, p_ray, d_ray, raio=0.0105, rot=0.0, tag=14, tag_perola=12):
    """Florzinha aplicada: 5 pétalas estufadas e pérola no miolo."""
    fr = _frame(alvo, p_ray, d_ray, rot)
    if fr is None: return []
    p, n, x, y = fr; antes = set(bm.verts)
    for k in range(5):
        a = 2 * np.pi * k / 5 + rot
        rd = x * np.cos(a) + y * np.sin(a); tg = n.cross(rd)
        _elipsoide(bm, p + rd * raio * 0.52 + n * 0.0028, (rd, tg, n), (raio * 0.50, raio * 0.40, 0.0030), tag, u=12, v=8)
    _elipsoide(bm, p + n * 0.0050, (x, y, n), (raio * 0.27, raio * 0.27, raio * 0.25), tag_perola, u=12, v=8)
    return [v for v in bm.verts if v not in antes]


def fio(bm, alvo, a, b, raio=0.0007, tag=15, n_pts=8, sobe=0.0018):
    """Fio dourado (cabinho da cereja) assentado no tecido entre os pontos a e b (já na superfície)."""
    pts = []
    for k in range(n_pts + 1):
        q = a.lerp(b, k / n_pts); h = alvo.find_nearest(q)
        nn = h[1] if h[1].dot(Vector((q.x, q.y - 0.03, 0))) > 0 else -h[1]
        pts.append(h[0] + nn * sobe)
    antes = set(bm.verts)
    dt.tubo(bm, pts, raio, seg=6, tag=tag)
    return [v for v in bm.verts if v not in antes]


def por_fora(bm, alvo, verts, folga=0.0012):
    """Aplique nunca entra no short: vértice abaixo de 'folga' da superfície vai para fora pela normal."""
    for v in verts:
        h = alvo.find_nearest(v.co)
        if h[0] is None: continue
        nn = h[1] if h[1].dot(Vector((v.co.x, v.co.y - 0.03, 0))) > 0 else -h[1]
        d = (v.co - h[0]).dot(nn)
        if d < folga: v.co += nn * (folga - d)


def short15(P=SHORT15, aplique='lacos'):
    bm, lay = base_short(P)
    babado(bm, P, lay)
    alvo3 = jeans._so_tags(bm, {3})
    dt.botao(bm, alvo3, Vector((0.002, -0.5, P['z_cos'] - P['cos'] * 0.42)), Vector((0, 1, 0)), raio=0.0062, alto=0.0028, tag=7)
    alvo0 = jeans._so_tags(bm, {0})
    dt.botao(bm, alvo0, Vector((0.002, -0.5, P['z_cos'] - P['cos'] - 0.013)), Vector((0, 1, 0)), raio=0.0062, alto=0.0028, tag=7)
    dobra_barra(bm, P, lay, h=P['cano'])
    alvo = jeans._so_tags(bm, {0, 11})
    novos = []
    F = Vector((0, 1, 0))
    if aplique == 'lacos':      # foto: laço grande na perna direita (no alto, perto do bolso) e na esquerda (perto da barra)
        novos += laco(bm, alvo, Vector((-0.088, -0.5, 0.700)), F, larg=0.074, alto=0.044, rot=np.radians(-14))
        novos += laco(bm, alvo, Vector((0.080, -0.5, 0.638)), F, larg=0.070, alto=0.042, rot=np.radians(10))
    else:                       # variação: lacinho + flores pêssego com pérola (cereja)
        for (lx, lz, flores, rot) in ((-0.094, 0.700, [(-0.112, 0.668), (-0.090, 0.664), (-0.070, 0.668)], -8),
                                     (0.084, 0.660, [(0.073, 0.628), (0.096, 0.630)], 8)):
            novos += laco(bm, alvo, Vector((lx, -0.5, lz)), F, larg=0.032, alto=0.020, rot=np.radians(rot), caudas=True)
            hb = alvo.ray_cast(Vector((lx, -0.5, lz)), F, 1.0)
            for (fx, fz) in flores:
                hf = alvo.ray_cast(Vector((fx, -0.5, fz + 0.010)), F, 1.0)
                if hb[0] is not None and hf[0] is not None: novos += fio(bm, alvo, hb[0], hf[0])
                novos += flor(bm, alvo, Vector((fx, -0.5, fz)), F, raio=0.0105, rot=np.radians(fx * 900))
    por_fora(bm, alvo, novos)
    corpo_min(bm, 0.0015)
    return bm


# ================================================================== pintores e configs dos shorts 14 e 15
ARTE_M = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/"


def pintar_fiapos(A, X, Y, Z, tag, at, cor, cor_fio, larg=0.008):
    """Barra desfiada: faixa de fios soltos claros (trama branca do jeans) descendo até a beira; mais densa embaixo."""
    h = at('aj_h')
    ok = A.math('MULTIPLY', eh(A, tag, 0, 10), A.math('LESS_THAN', h, larg))
    w = A.math('MAXIMUM', A.math('SUBTRACT', 1.0, A.math('DIVIDE', h, larg)), 0.0)
    ang = A.math('ARCTAN2', A.math('SUBTRACT', Y, 0.03), A.math('SUBTRACT', A.math('ABSOLUTE', X), 0.061))
    nz = _ruido(A, 160.0, 2.0)
    fios = A.math('GREATER_THAN', A.math('SINE', A.math('ADD', A.math('MULTIPLY', ang, 700.0), A.math('MULTIPLY', nz, 9.0))), 0.15)
    fios = A.math('MULTIPLY', fios, A.math('GREATER_THAN', A.math('ADD', w, A.math('MULTIPLY', _ruido(A, 300.0), 0.7)), 0.75))
    cor = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', w, 0.35), ok), cor, cor_fio)
    cor = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', fios, ok), 0.85), cor, cor_fio)
    return cor, A.math('MULTIPLY', A.math('MULTIPLY', fios, ok), 0.8)


def pintar_bordado(A, X, Y, Z, tag, at, cor, arq, caixa, tags=(5,), alto=1.3):
    """Bordado chapado na frente (coordenadas x/z do objeto), com relevo dos pontos."""
    x0, x1, z0, z1 = caixa
    mu = A.n('ShaderNodeMapRange', clamp=False); mu.inputs['From Min'].default_value = x0; mu.inputs['From Max'].default_value = x1; A.l(X, mu.inputs['Value'])
    mv = A.n('ShaderNodeMapRange', clamp=False); mv.inputs['From Min'].default_value = z0; mv.inputs['From Max'].default_value = z1; A.l(Z, mv.inputs['Value'])
    cb = A.n('ShaderNodeCombineXYZ'); A.l(mu.outputs['Result'], cb.inputs['X']); A.l(mv.outputs['Result'], cb.inputs['Y'])
    ti = A.n('ShaderNodeTexImage', extension='CLIP', interpolation='Cubic'); ti.image = bpy.data.images.load(ARTE_M + arq, check_existing=True)
    A.l(cb.outputs[0], ti.inputs['Vector'])
    ok = A.math('MULTIPLY', A.math('MULTIPLY', ti.outputs['Alpha'], A.math('LESS_THAN', Y, 0.03)), eh(A, tag, *tags))
    cor = A.mix(ok, cor, ti.outputs['Color'])
    linhas = A.math('MULTIPLY', A.math('SINE', A.math('MULTIPLY', A.math('ADD', X, Z), 2600.0)), 0.25)
    return cor, A.math('MULTIPLY', ok, A.math('ADD', alto, linhas))


def pintar_canais(A, X, Y, Z, tag, at, cor, zs, linha, tags=(3,)):
    """Pespontos horizontais do cós franzido (canais do elástico)."""
    ok = eh(A, tag, *tags); ln = A._val(0.0)
    for z in zs: ln = A.math('MAXIMUM', ln, _linha_dist(A, Z, z, 0.0004))
    traco = A.math('LESS_THAN', A.math('FRACT', A.math('DIVIDE', A.math('ADD', X, Y), 0.0036)), 0.6)
    ln = A.math('MULTIPLY', A.math('MULTIPLY', ln, traco), ok)
    return A.mix(ln, cor, linha), A.math('MULTIPLY', ln, -1.2)


def pintar_organza(A, X, Y, Z, tag, at, cor, tags=(13,)):
    """Organza: o azul do short aparece de leve pelo tecido fino, vincos finos claros (fio brilhante)."""
    ok = eh(A, tag, *tags)
    nz = _ruido(A, 90.0, 2.0)
    cor = A.mix(A.math('MULTIPLY', A.math('MULTIPLY_ADD', nz, 0.35, 0.10), ok), cor, (0.45, 0.55, 0.72, 1.0))
    vinco = A.math('GREATER_THAN', A.math('SINE', A.math('ADD', A.math('MULTIPLY', A.math('ADD', X, Z), 700.0), A.math('MULTIPLY', nz, 14.0))), 0.97)
    cor = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', vinco, ok), 0.25), cor, (1.0, 1.0, 1.0, 1.0))
    return cor, A.math('MULTIPLY', A.math('MULTIPLY', vinco, 0.3), ok)


A14 = {
    'azul': dict(base='#6F82A6', linha='#D2BE96', clara='#A3B5D2', escura='#4A5978', desbota='#9FB2CF', fio='#DCE2EA', barra='desfiada'),
    'preto': dict(base='#383536', linha='#C9C4BA', clara='#5B5859', escura='#222021', desbota='#5E5B5C', cano='#6C6A6B', barra='dobrada'),
}
BORDADO14 = ('A14_margaridas.png', (0.048, 0.106, 0.642, 0.6855))


def pintores_a14(V, P=SHORT14):
    J = dict(linha=_lin(V['linha']), lavagem=dict(clara=_lin(V['clara']), escura=_lin(V['escura']), escala=22.0, limiar=0.50, forca=1.8),
             desbota=dict(cor=_lin(V['desbota']), forca=0.7, bigodes=0.4), braguilha=True, z_braguilha=0.772,
             z_cos_baixo=P['z_cos'] - P['cos'], pala=(0.770, 0.792), z_perna=0.80, tags_tecido=(0, 3, 4, 5, 10, 11))
    ps = [lambda A, X, Y, Z, tag, at, cor: pintar_jeans(A, X, Y, Z, tag, at, cor, J),
          lambda A, X, Y, Z, tag, at, cor: pintar_elastico(A, X, Y, Z, tag, cor),
          lambda A, X, Y, Z, tag, at, cor: pintar_bordado(A, X, Y, Z, tag, at, cor, BORDADO14[0], BORDADO14[1])]
    if V['barra'] == 'desfiada':
        ps.append(lambda A, X, Y, Z, tag, at, cor: pintar_fiapos(A, X, Y, Z, tag, at, cor, _lin(V['fio'])))
    return ps


def cfg_a14(V):
    c = _cfg_a14(V); c['barra_crua'] = V['barra'] == 'desfiada'; return c


def _cfg_a14(V):
    return cfg_jeans(_lin(V['base']), _lin(V['linha']), extra={4: _lin(V['base']), 7: _lin('#C3C6CA'), 11: _lin(V.get('cano', V['base']))},
                     rug={7: 0.30}, metal={7: 1.0})


A15 = {'azul': dict(base='#8EA4C8', linha='#D9C79D', clara='#B6C8E3', escura='#6F84A8', desbota='#B3C5E0')}
COR15 = dict(organza='#F3F5F7', flor='#F4A58B', perola='#F6F2EA', fio='#C9A34E')


def pintores_a15(V, P=SHORT15):
    zc = P['z_cos'] - P['cos']
    J = dict(linha=_lin(V['linha']), lavagem=dict(clara=_lin(V['clara']), escura=_lin(V['escura']), escala=18.0, limiar=0.55, forca=1.2),
             desbota=dict(cor=_lin(V['desbota']), forca=0.6), bolso_curvo=(0.124, zc, 0.052, 0.080), braguilha=True, z_braguilha=0.758,
             z_cos_baixo=zc, pala=(0.765, 0.786), z_perna=0.80, tags_tecido=(0, 3, 5, 10, 11))
    canais = (zc + P['cos'] * 0.34, zc + P['cos'] * 0.67, P['z_cos'] - 0.0035)
    return [lambda A, X, Y, Z, tag, at, cor: pintar_jeans(A, X, Y, Z, tag, at, cor, J),
            lambda A, X, Y, Z, tag, at, cor: pintar_elastico(A, X, Y, Z, tag, cor, n=64, amp=1.8, escurece=0.28),
            lambda A, X, Y, Z, tag, at, cor: pintar_canais(A, X, Y, Z, tag, at, cor, canais, _lin(V['linha'])),
            lambda A, X, Y, Z, tag, at, cor: pintar_organza(A, X, Y, Z, tag, at, cor)]


def cfg_a15(V):
    return cfg_jeans(_lin(V['base']), _lin(V['linha']),
                     extra={7: _lin('#C9CCD0'), 12: _lin(COR15['perola']), 13: _lin(COR15['organza']), 14: _lin(COR15['flor']), 15: _lin(COR15['fio'])},
                     rug={7: 0.28, 12: 0.22, 13: 0.40, 14: 0.75, 15: 0.35}, metal={7: 1.0, 15: 1.0},
                     sem=(6, 12, 3, 7, 8, 13, 14, 15)) | dict(mascara_r=[13], alfa=0.55)
