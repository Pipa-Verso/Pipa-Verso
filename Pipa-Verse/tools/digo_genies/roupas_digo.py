# 30/10/2026 — roupas do Digo no padrão da sessão de roupas (tools/roupas): mesmas bases (Camiseta_basica_base,
# Bermuda_elastico_base, Tenis_base), mesmas texturas assadas (texturas.fazer, 4 mapas Genies) e mesma preparação
# (preparar.py / exportar_unity.py). Ref: Npcs/DIgo 2 — camiseta vermelha lisa, bermuda com estampa corrida de "M",
# meias brancas, tênis cano baixo preto com biqueira e calcanhar azuis (coroa Reelo no lugar do swoosh).
import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx
importlib.reload(tx)
lin = tx.lin
ARTE = r"D:/Pipa Verse/Pipa-Verse/Roupas/Digo/arte/"
MARCA = (0.1234, 0.4567, 0.7891, 1.0)    # cores provisórias para achar os nós (cor base / painel) e trocar
MARCA2 = (0.7891, 0.1234, 0.4567, 1.0)
AZUL = lin('#2EA7E8')

# 30/10: costura e acabamento no padrão das roupas do jogador (texturas.py): pesponto aparente a 4 mm de toda costura
# em linha de tom mais escuro, ribana canelada na gola; bermuda com pesponto vinho; meia e tênis com pesponto discreto
CAMISETA = tx._qs(lin('#C3141D'), linha=lin('#7E0B12'), pesponto=1.0, canelado=dict(passo=0.0028, tags=(9,), forca=0.8))
BERMUDA = dict(tecido='terlenka', tile=0.10, var=0.25, forca_trama=0.5, rugas=0.7,
               cores={0: MARCA, 8: lin('#E8E6DE'), 7: lin('#2A2A2A')},
               rug={0: 0.62, 3: 0.85, 8: 0.85, 7: 0.45}, linha=lin('#3A0A12'), pesponto=1.0, sem_pesponto=[7, 8],
               canelado=dict(passo=0.0045, tags=(3,), forca=0.9),
               corrida=dict(arq=ARTE + 'Digo_bermuda_M.png', lado=0.20, xc=0.065, yc=0.025, voltas=2))
TENIS = tx._tn(lin('#141414'), MARCA2, lin('#F2F1EC'), lin('#141414'), None,
               tn=dict(ilhoses=False), calcanhar=AZUL, forro=lin('#141414'), lingua=lin('#141414'))
TENIS.update(linha=lin('#4A4A4A'), pesponto=0.8, sem_pesponto=[1, 2, 3, 7, 8])
TENIS['estampas'] = [dict(arq=ARTE + 'Digo_coroa_azul.png', eixo='lado', caixa=(0.005, 0.080, 0.052 - 0.0225, 0.052 + 0.0225), tags=(0,))]


def _estampa_corrida(o, cfg):
    """Troca a cor base pela estampa corrida enrolada em cilindro em volta de cada perna (N ladrilhos inteiros na volta:
    sem emenda; o encontro fica na parte de dentro da perna). Projeção em caixa dobrava as letras nas laterais."""
    m = bpy.data.materials['assar_' + o.name]; nt = m.node_tree; A = tx.N(nt)
    base = [n for n in nt.nodes if n.type == 'MIX' and n.data_type == 'RGBA' and not n.inputs[6].is_linked
            and abs(n.inputs[6].default_value[0] - MARCA[0]) < 1e-4 and abs(n.inputs[6].default_value[2] - MARCA[2]) < 1e-4][0]
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(nt.nodes.new('ShaderNodeTexCoord').outputs['Object'], sep.inputs[0])
    # cada perna tem o próprio cilindro (centro em +xc ou -xc): no meio da frente/costas a estampa encontra como numa
    # costura de verdade, sem espelhar
    lado = A.math('SUBTRACT', A.math('MULTIPLY', A.math('GREATER_THAN', sep.outputs['X'], 0.0), 2.0), 1.0)
    dx = A.math('SUBTRACT', sep.outputs['X'], A.math('MULTIPLY', lado, cfg['xc']))
    dy = A.math('SUBTRACT', sep.outputs['Y'], cfg['yc'])
    u = A.math('ADD', A.math('MULTIPLY', A.math('ARCTAN2', dy, dx), cfg['voltas'] / 6.283185), A.math('MULTIPLY', lado, 0.25))
    v = A.math('DIVIDE', sep.outputs['Z'], cfg['lado'])
    cb = nt.nodes.new('ShaderNodeCombineXYZ'); nt.links.new(u, cb.inputs['X']); nt.links.new(v, cb.inputs['Y'])
    ti = nt.nodes.new('ShaderNodeTexImage'); ti.interpolation = 'Cubic'; ti.extension = 'REPEAT'
    ti.image = bpy.data.images.load(cfg['arq'], check_existing=True); ti.image.colorspace_settings.name = 'sRGB'
    nt.links.new(cb.outputs[0], ti.inputs['Vector'])
    nt.links.new(ti.outputs['Color'], base.inputs[6]); nt.links.new(ti.outputs['Color'], base.inputs[7])


def _biqueira(o):
    """Tênis do Digo (AJ1 low da ref): só a biqueira azul, sem a faixa baixa do texturas (o meio do pé fica preto)."""
    m = bpy.data.materials['assar_' + o.name]; nt = m.node_tree; A = tx.N(nt)
    mx = [n for n in nt.nodes if n.type == 'MIX' and n.data_type == 'RGBA' and not n.inputs[7].is_linked
          and abs(n.inputs[7].default_value[0] - MARCA2[0]) < 1e-4 and abs(n.inputs[7].default_value[2] - MARCA2[2]) < 1e-4][0]
    mx.inputs[7].default_value = AZUL
    mult = mx.inputs[0].links[0].from_node                     # pan * cabedal
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(nt.nodes.new('ShaderNodeTexCoord').outputs['Object'], sep.inputs[0])
    Y, Z = sep.outputs['Y'], sep.outputs['Z']
    t = A.math('MINIMUM', A.math('MAXIMUM', A.math('DIVIDE', A.math('SUBTRACT', -0.105, Y), 0.050), 0.0), 1.0)
    t = A.math('MULTIPLY', A.math('MULTIPLY', t, t), A.math('SUBTRACT', 3.0, A.math('MULTIPLY', t, 2.0)))
    lim = A.math('MULTIPLY_ADD', t, 0.095, -0.008)
    nt.links.new(A.math('LESS_THAN', Z, lim), mult.inputs[0])


def fazer(nome, cfg):
    """texturas.fazer com o passo extra da estampa corrida (entre montar o material e assar)."""
    o = bpy.data.objects[nome]
    for c in o.users_collection:
        lc = bpy.context.view_layer.layer_collection.children.get(c.name)
        if lc: lc.hide_viewport = False; lc.exclude = False
    o.hide_viewport = False; o.hide_render = False; o.hide_set(False)
    tx.uv_map1(o); tx.atributo_borda(o)
    m, final, rug, met = tx.material_assar(o, cfg)
    if 'corrida' in cfg: _estampa_corrida(o, cfg['corrida'])
    if cfg.get('tenis'): _biqueira(o)
    s = tx.assar(o, m, final, rug, met, cfg)
    alb, nor, ms = tx.gravar(o, s, cfg)
    tx.material_final(o, alb, nor, ms)
    print(nome, 'ok', len(o.data.polygons), 'faces')


def copiar(base, nome):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
    b = bpy.data.objects[base]
    o = b.copy(); o.data = b.data.copy(); o.name = nome
    bpy.data.collections['Digo_roupas'].objects.link(o); o.hide_viewport = o.hide_render = False
    return o


# bermuda da ref: barra logo acima do joelho e perna larga (a base elástica da loja termina no meio da coxa)
BERMUDA_FORMA = dict(z_corte=0.395, r_coxa=0.084, r_barra=0.092)


def bermuda_base():
    import bermuda, camisa
    importlib.reload(bermuda)
    import calca, numpy as np
    P = dict(bermuda.ELASTICO, **BERMUDA_FORMA)
    bm = bermuda.montar(P, 'elastico')
    # perna reta até a barra: abaixo de 0,62 escala cada faixa de 1 cm em volta do centro da perna até o raio de fora
    # (percentil 90) chegar ao alvo (coxa -> barra); as duas camadas da bainha escalam juntas
    zt, zb = 0.62, P['z_corte']
    def alvo(z): return P['r_coxa'] + (P['r_barra'] - P['r_coxa']) * min(1, max(0, (zt - z) / (zt - zb)))
    vs = [v for v in bm.verts if v.co.z < zt]
    for lado in (1, -1):
        c = calca.PERNA[lado]; L = [v for v in vs if (v.co.x > 0) == (lado > 0)]
        Z = np.array([v.co.z for v in L]); Rr = np.array([np.hypot(v.co.x - c[0], v.co.y - c[1]) for v in L])
        zs = np.arange(zb - 0.03, zt + 0.011, 0.01); esc = []
        for z in zs:
            m = np.abs(Z - z) < 0.008
            esc.append(max(1.0, alvo(z) / np.percentile(Rr[m], 90)) if m.sum() > 8 else 1.0)
        esc = np.convolve(np.pad(esc, 2, mode='edge'), np.ones(5) / 5, 'valid')
        for v, z in zip(L, Z):
            k = np.interp(z, zs, esc) * 1.0
            k = 1 + (k - 1) * min(1.0, (zt - z) / 0.05)
            v.co.x = c[0] + (v.co.x - c[0]) * k; v.co.y = c[1] + (v.co.y - c[1]) * k
    o = camisa.objeto('Bermuda_Digo_base', bm, 'Digo_roupas', (0.2, 0.2, 0.2, 1))
    o.hide_viewport = o.hide_render = True
    return o


PECAS = (('Camiseta_basica_base', 'Camiseta_Digo', CAMISETA), ('Bermuda_Digo_base', 'Bermuda_Digo', BERMUDA),
         ('Tenis_base', 'Tenis_Digo', TENIS))


def tudo(so=None):
    for base, nome, cfg in PECAS:
        if so and nome not in so: continue
        o = copiar(base, nome); fazer(nome, cfg)
        if nome.startswith('Tenis'):
            for p in o.data.polygons: p.use_smooth = True
    bpy.data.objects['Camiseta_basica_base'].hide_viewport = True
    for n in ('Bermuda_Digo_base', 'Bermuda_elastico_base', 'Tenis_base', 'Camiseta_basica_base'): bpy.data.objects[n].hide_render = bpy.data.objects[n].hide_viewport = True


# ---- meias brancas (cano médio): casca da pele da perna/pé do Corpo_F, de dentro do tênis (z 6 cm) até 20 cm,
# 1,6 mm por fora da pele, punho canelado de 2,5 cm com borda virada para dentro (espessura 2 mm). Peça 0 = malha, 3 = punho.
MEIA = dict(tecido='cotton_jersey', tile=0.05, var=0.25, forca_trama=0.5, rugas=0.35,
            cores={0: lin('#F1F0EC'), 3: lin('#F1F0EC')}, rug={0: 0.88, 3: 0.90}, linha=lin('#F1F0EC'), pesponto=0.0,
            sem_pesponto=[0, 3])         # meia de verdade não tem pesponto à vista
Z0, Z1, FOLGA, PUNHO = 0.06, 0.20, 0.0016, 0.025


def montar_meia():
    import bmesh
    pele = bpy.data.objects['Corpo_F_6_pele']
    bm = bmesh.new(); bm.from_mesh(pele.data)
    for z, manter_cima in ((Z0, True), (Z1, False)):
        geo = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geo, plane_co=(0, 0, z), plane_no=(0, 0, 1))
        fora = [f for f in bm.faces if (f.calc_center_median().z < z) == manter_cima]
        bmesh.ops.delete(bm, geom=fora, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0002)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True, smooth=0.5)
    bm.normal_update()
    for v in bm.verts: v.co = v.co + v.normal * FOLGA
    lay = bm.faces.layers.int.new('peca')
    for f in bm.faces: f[lay] = 3 if f.calc_center_median().z > Z1 - PUNHO else 0
    # borda de cima virada para dentro (dobra do punho): 2 mm para dentro (rumo ao eixo da perna) e 12 mm para baixo
    from mathutils import Vector
    topo = [e for e in bm.edges if e.is_boundary and all(v.co.z > Z1 - 0.003 for v in e.verts)]
    vt = {v for e in topo for v in e.verts}
    centro = {s_: sum((v.co for v in vt if (v.co.x > 0) == (s_ > 0)), Vector()) / max(1, sum(1 for v in vt if (v.co.x > 0) == (s_ > 0))) for s_ in (1, -1)}
    def dentro(v):
        d = centro[1 if v.co.x > 0 else -1] - v.co; d.z = 0; return d.normalized()
    r = bmesh.ops.extrude_edge_only(bm, edges=topo)
    nv = [v for v in r['geom'] if isinstance(v, bmesh.types.BMVert)]
    for v in nv: v.co = v.co + dentro(v) * 0.002 + Vector((0, 0, 0.0006))
    ne = [e for e in r['geom'] if isinstance(e, bmesh.types.BMEdge) and e.is_boundary]
    r2 = bmesh.ops.extrude_edge_only(bm, edges=ne)
    nv2 = [v for v in r2['geom'] if isinstance(v, bmesh.types.BMVert)]
    for v in nv2: v.co.z -= 0.012
    for f in bm.faces:
        if f[lay] != 3 and any(v in nv or v in nv2 for v in f.verts): f[lay] = 3
    bm.normal_update()
    return bm


def meia():
    import camisa
    o = camisa.objeto('Meia_Digo', montar_meia(), 'Digo_roupas', (0.95, 0.95, 0.95, 1))
    fazer('Meia_Digo', MEIA)
    return o
