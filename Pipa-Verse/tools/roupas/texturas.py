# 29/10/2026 — texturas das fardas (gari e policial) no padrão Genies: UV único "map1", 4 mapas por peça
#   <peça>_AlbedoTransparency.png (cor; alfa branco)   <peça>_Normal.png (OpenGL)
#   <peça>_MetallicSmoothness.png (R = metal, A = lisura) <peça>_RGBAMask.png (preto = tecido principal, vermelho =
#   faixas/etiquetas, verde = metal; alfa preto = detalhe preservado)
# Assadas no Cycles (CPU — a GPU está cheia com o Unity) a partir de um material procedural feito nas coordenadas do
# objeto: tecido (trama do Poly Haven projetada em caixa), pespontos a 4 mm de toda borda/costura (atributo 'borda',
# distância medida pela malha), faixas limão/prata, botões com relevo, cordão trançado, arte própria da etiqueta e do escudo.
import bpy, bmesh, numpy as np, os, math
from mathutils import Vector

RAIZ = r"D:/Pipa Verse/Pipa-Verse"
TEX = RAIZ + "/Roupas/tex"; ARTE = TEX + "/arte/"
PH = RAIZ + "/Texturas gratuitas/polyhaven/"
os.makedirs(TEX, exist_ok=True)
RES = 2048


def lin(h):
    """#rrggbb (sRGB) -> cor linear RGBA."""
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple((x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4) for x in c) + (1.0,)


# ---------------------------------------------------------------- UV e atributo de distância à borda
def uv_map1(o):
    me = o.data
    for uv in list(me.uv_layers):
        if uv.name == 'map1': me.uv_layers.remove(uv)
    uv = me.uv_layers.new(name='map1'); me.uv_layers.active = uv; uv.active_render = True
    for ob in bpy.context.view_layer.objects: ob.select_set(False)
    o.hide_viewport = False; o.select_set(True); bpy.context.view_layer.objects.active = o
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0],
                                               active_object=o, object=o, selected_objects=[o], selected_editable_objects=[o]):
                    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
                    bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.004, area_weight=0.0,
                                             correct_aspect=True, scale_to_bounds=False)
                    bpy.ops.uv.pack_islands(rotate=True, margin=0.004)
                    bpy.ops.object.mode_set(mode='OBJECT')
                return


def atributo_borda(o):
    """'borda' = distância (m, pela malha) até a costura mais perto: borda aberta ou troca de peça (tag)."""
    bm = bmesh.new(); bm.from_mesh(o.data); lay = bm.faces.layers.int.get('peca')
    bm.verts.ensure_lookup_table()
    fonte = set()
    for e in bm.edges:
        fs = e.link_faces
        if len(fs) < 2 or (lay is not None and len({f[lay] for f in fs}) > 1) or not e.smooth:
            fonte.update(v.index for v in e.verts)
    import heapq
    d = np.full(len(bm.verts), 1.0); h = []
    for i in fonte: d[i] = 0.0; heapq.heappush(h, (0.0, i))
    while h:
        dist, i = heapq.heappop(h)
        if dist > d[i] or dist > 0.03: continue
        v = bm.verts[i]
        for e in v.link_edges:
            j = e.other_vert(v).index; nd = dist + e.calc_length()
            if nd < d[j]: d[j] = nd; heapq.heappush(h, (nd, j))
    bm.free()
    a = o.data.attributes.get('borda') or o.data.attributes.new('borda', 'FLOAT', 'POINT')
    a.data.foreach_set('value', d.astype(np.float32))


# ---------------------------------------------------------------- material procedural de assar
class N:
    """Atalho para montar nós."""
    def __init__(self, nt): self.nt = nt
    def n(self, tipo, **kw):
        no = self.nt.nodes.new(tipo)
        for k, v in kw.items():
            if k.startswith('i_'): no.inputs[int(k[2:])].default_value = v
            else: setattr(no, k, v)
        return no
    def l(self, a, b): self.nt.links.new(a, b)
    def _val(self, v):
        no = self.nt.nodes.new('ShaderNodeValue'); no.outputs[0].default_value = v; return no.outputs[0]
    def math(self, op, a, b=None, c=None, clamp=False):
        no = self.nt.nodes.new('ShaderNodeMath'); no.operation = op; no.use_clamp = clamp
        for k, x in enumerate((a, b, c)):
            if x is None: continue
            if isinstance(x, (int, float)): no.inputs[k].default_value = x
            else: self.l(x, no.inputs[k])
        return no.outputs[0]
    def mix(self, fator, a, b):
        no = self.nt.nodes.new('ShaderNodeMix'); no.data_type = 'RGBA'
        for sock, x in ((no.inputs[0], fator), (no.inputs[6], a), (no.inputs[7], b)):
            if isinstance(x, (tuple, list)): sock.default_value = x
            elif isinstance(x, (int, float)): sock.default_value = x
            else: self.l(x, sock)
        return no.outputs[2]


def _jeans(A, sep, tag, cor_out, J):
    """Jeans 5 bolsos (29/10): costuras da perna (lateral e interna, linha dupla), curva do bolso da frente, braguilha em J,
    pala de trás em V, rebites; desbotado nas coxas/joelhos/assento, bigodes, lavagem ácida/neve, rasgos com fios,
    remendo escuro atrás do rasgo e respingos de tinta. Tudo em coordenadas do objeto (frente = y < 0,03)."""
    X, Y, Z = sep.outputs['X'], sep.outputs['Y'], sep.outputs['Z']
    ax = A.math('ABSOLUTE', X)
    frente = A.math('LESS_THAN', Y, 0.03); tras = A.math('SUBTRACT', 1.0, frente)
    def faixa(v, a, b):
        return A.math('MULTIPLY', A.math('GREATER_THAN', v, a), A.math('LESS_THAN', v, b))
    def elipse(cx, cz, rx, rz):           # 1 no centro, 0 na borda (suave)
        dx = A.math('DIVIDE', A.math('SUBTRACT', ax, cx), rx); dz = A.math('DIVIDE', A.math('SUBTRACT', Z, cz), rz)
        r2 = A.math('ADD', A.math('MULTIPLY', dx, dx), A.math('MULTIPLY', dz, dz))
        return A.math('MAXIMUM', A.math('SUBTRACT', 1.0, r2), 0.0)
    base_tecido = A._val(0.0)
    for k in (0, 5, 10): base_tecido = A.math('MAXIMUM', base_tecido, A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', tag, k)), 0.5))
    # --- lavagem (marmorizado ácido/neve): ruído forte, limiar
    lv = J.get('lavagem')
    if lv:
        nz = A.n('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = lv.get('escala', 18.0); nz.inputs['Detail'].default_value = 10.0
        nz.inputs['Roughness'].default_value = 0.62; nz.inputs['Distortion'].default_value = lv.get('distorce', 1.2)
        if lv.get('alongar'):              # amassado: estrias verticais (ruído esticado em z)
            esc_ = A.n('ShaderNodeVectorMath', operation='MULTIPLY'); A.l(A.n('ShaderNodeTexCoord').outputs['Object'], esc_.inputs[0])
            esc_.inputs[1].default_value = (1.0, 1.0, lv['alongar']); A.l(esc_.outputs[0], nz.inputs['Vector'])
        else:
            A.l(A.n('ShaderNodeTexCoord').outputs['Object'], nz.inputs['Vector'])
        claro = A.math('MULTIPLY', A.math('MAXIMUM', A.math('SUBTRACT', nz.outputs['Fac'], lv.get('limiar', 0.52)), 0.0), 1.0 / max(0.01, 1 - lv.get('limiar', 0.52)))
        claro = A.math('MINIMUM', A.math('MULTIPLY', claro, lv.get('forca', 2.2)), 1.0)
        escuro = A.math('MULTIPLY', A.math('MAXIMUM', A.math('SUBTRACT', lv.get('limiar', 0.52) - 0.12, nz.outputs['Fac']), 0.0), 3.0)
        cor_out = A.mix(A.math('MULTIPLY', A.math('MINIMUM', escuro, 1.0), base_tecido), cor_out, lv['escura'])
        cor_out = A.mix(A.math('MULTIPLY', claro, base_tecido), cor_out, lv['clara'])
    # --- desbotado (coxas, joelhos, assento) e bigodes
    db = J.get('desbota')
    if db:
        m = A.math('MAXIMUM', A.math('MULTIPLY', elipse(0.066, 0.55, 0.048, 0.16), frente), A.math('MULTIPLY', A.math('MULTIPLY', elipse(0.062, 0.40, 0.030, 0.085), 0.55), frente))
        m = A.math('MAXIMUM', m, A.math('MULTIPLY', elipse(0.07, 0.715, 0.06, 0.055), tras))
        nz2 = A.n('ShaderNodeTexNoise'); nz2.inputs['Scale'].default_value = 40.0; nz2.inputs['Detail'].default_value = 6.0
        A.l(A.n('ShaderNodeTexCoord').outputs['Object'], nz2.inputs['Vector'])
        m = A.math('MULTIPLY', A.math('MULTIPLY', m, A.math('MULTIPLY_ADD', nz2.outputs['Fac'], 0.8, 0.6)), db['forca'])
        cor_out = A.mix(A.math('MULTIPLY', A.math('MINIMUM', m, 1.0), base_tecido), cor_out, db['cor'])
        if db.get('bigodes'):
            w = A.math('SINE', A.math('MULTIPLY', A.math('ADD', Z, A.math('MULTIPLY', ax, 0.55)), 330.0))
            w = A.math('MULTIPLY', A.math('MAXIMUM', A.math('SUBTRACT', w, 0.86), 0.0), 7.0)
            nb = A.n('ShaderNodeTexNoise'); nb.inputs['Scale'].default_value = 70.0; A.l(A.n('ShaderNodeTexCoord').outputs['Object'], nb.inputs['Vector'])
            w = A.math('MULTIPLY', w, A.math('MAXIMUM', A.math('SUBTRACT', nb.outputs['Fac'], 0.38), 0.0))
            reg = A.math('MULTIPLY', A.math('MULTIPLY', faixa(Z, 0.635, 0.715), faixa(ax, 0.018, 0.105)), frente)
            cor_out = A.mix(A.math('MINIMUM', A.math('MULTIPLY', A.math('MULTIPLY', w, reg), db['bigodes'] * 1.6), 0.8), cor_out, db['cor'])
    # --- remendos escuros (atrás dos rasgos) e rasgos com fios brancos atravessados
    co = A.n('ShaderNodeTexCoord').outputs['Object']
    for (rx, rz, rw, rh) in (J.get('remendos', [])):
        lado_ok = A.math('GREATER_THAN', A.math('MULTIPLY', X, 1.0 if rx > 0 else -1.0), 0.0); ok = A.math('MULTIPLY', frente, lado_ok)
        pw, ph = rw / 2, rh / 2
        dxp = A.math('ABSOLUTE', A.math('SUBTRACT', ax, abs(rx))); dzp = A.math('ABSOLUTE', A.math('SUBTRACT', Z, rz))
        dentro_p = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', dxp, pw), A.math('LESS_THAN', dzp, ph)), ok)
        borda_p = A.math('MINIMUM', A.math('SUBTRACT', pw, dxp), A.math('SUBTRACT', ph, dzp))         # distância até a borda (m)
        cor_out = A.mix(A.math('MULTIPLY', dentro_p, 0.18), cor_out, J['remendo_claro'])      # mesma lavagem, só um tom mais claro
        sombra = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', borda_p), 0.0009), ok), A.math('LESS_THAN', A.math('MAXIMUM', A.math('SUBTRACT', dxp, pw), A.math('SUBTRACT', dzp, ph)), 0.0009))
        cor_out = A.mix(A.math('MULTIPLY', sombra, 0.7), cor_out, J['remendo'])
        trc = A.math('LESS_THAN', A.math('FRACT', A.math('DIVIDE', A.math('ADD', X, Z), 0.0030)), 0.6)
        cost = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', borda_p, 0.0030)), 0.00032), dentro_p), trc)
        cor_out = A.mix(cost, cor_out, J.get('linha_remendo', J['linha']))
        # buraco: retângulo menor, de borda roída, mostrando o tecido preto de baixo; fios brancos soltos atravessando
        hw, hh = rw * 0.30, rh * 0.24
        nzb = A.n('ShaderNodeTexNoise'); nzb.inputs['Scale'].default_value = 260.0; nzb.inputs['Detail'].default_value = 3.0; A.l(co, nzb.inputs['Vector'])
        roi = A.math('MULTIPLY', A.math('SUBTRACT', nzb.outputs['Fac'], 0.5), 0.006)
        cxh = abs(rx) + rw * 0.05; czh = rz + rh * 0.08
        bur = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ADD', A.math('ABSOLUTE', A.math('SUBTRACT', ax, cxh)), roi), hw),
                                                   A.math('LESS_THAN', A.math('ADD', A.math('ABSOLUTE', A.math('SUBTRACT', Z, czh)), roi), hh)), ok)
        cor_out = A.mix(bur, cor_out, J['remendo'])
        nzf = A.n('ShaderNodeTexNoise'); nzf.inputs['Scale'].default_value = 40.0; A.l(co, nzf.inputs['Vector'])
        fio = A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SINE', A.math('MULTIPLY', A.math('ADD', Z, A.math('MULTIPLY', nzf.outputs['Fac'], 0.022)), 330.0))), 0.16),
                     A.math('GREATER_THAN', nzf.outputs['Fac'], 0.56))
        cor_out = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', fio, bur), 0.95), cor_out, J.get('fio', lin('#E8E4DA')))
    co = A.n('ShaderNodeTexCoord').outputs['Object']
    for (rx, rz, rw, rh) in J.get('rasgos', []):
        # rasgo irregular (elipse deformada por ruído), fios brancos atravessados com falhas, borda desfiada mais clara
        lado_ok = A.math('GREATER_THAN', A.math('MULTIPLY', X, 1.0 if rx > 0 else -1.0), 0.0)
        dx = A.math('DIVIDE', A.math('SUBTRACT', ax, abs(rx)), rw / 2); dz = A.math('DIVIDE', A.math('SUBTRACT', Z, rz), rh / 2)
        nzr = A.n('ShaderNodeTexNoise'); nzr.inputs['Scale'].default_value = 90.0; nzr.inputs['Detail'].default_value = 4.0; A.l(co, nzr.inputs['Vector'])
        r2 = A.math('ADD', A.math('ADD', A.math('MULTIPLY', dx, dx), A.math('MULTIPLY', dz, dz)), A.math('MULTIPLY', A.math('SUBTRACT', nzr.outputs['Fac'], 0.5), 1.4))
        ok = A.math('MULTIPLY', frente, lado_ok)
        dentro = A.math('MULTIPLY', A.math('LESS_THAN', r2, 1.0), ok)
        halo = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', r2, 1.55), A.math('GREATER_THAN', r2, 1.0)), ok)
        if J.get('remendo'):
            pc = A.math('MULTIPLY', A.math('MULTIPLY', faixa(ax, abs(rx) - rw / 2 - 0.009, abs(rx) + rw / 2 + 0.009), faixa(Z, rz - rh / 2 - 0.011, rz + rh / 2 + 0.011)), ok)
            cor_out = A.mix(pc, cor_out, J['remendo'])
        fz = A.n('ShaderNodeTexNoise'); fz.inputs['Scale'].default_value = 600.0; A.l(co, fz.inputs['Vector'])
        # fios finos (~0,8 mm a cada 2,6 mm), ondulados e com falhas; vãos escuros
        fios = A.math('MULTIPLY', A.math('GREATER_THAN', A.math('SINE', A.math('MULTIPLY', A.math('ADD', Z, A.math('MULTIPLY', fz.outputs['Fac'], 0.0016)), 2400.0)), 0.55),
                      A.math('GREATER_THAN', fz.outputs['Fac'], 0.34))
        hz = A.n('ShaderNodeTexNoise'); hz.inputs['Scale'].default_value = 1100.0; hz.inputs['Detail'].default_value = 1.0; A.l(co, hz.inputs['Vector'])
        desf = A.mix(0.55, cor_out, J.get('fio', lin('#E8E4DA')))          # desfiado = fibras meio claras, finas
        cor_out = A.mix(A.math('MULTIPLY', halo, A.math('GREATER_THAN', hz.outputs['Fac'], 0.58)), cor_out, desf)
        cor_out = A.mix(dentro, cor_out, J.get('fundo_rasgo', (0.05, 0.05, 0.05, 1)) if not J.get('remendo') else J['remendo'])
        cor_out = A.mix(A.math('MULTIPLY', dentro, fios), cor_out, J.get('fio', lin('#E8E4DA')))
    # --- respingos de tinta
    if J.get('respingos'):
        vo = A.n('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value = 55.0
        A.l(A.n('ShaderNodeTexCoord').outputs['Object'], vo.inputs['Vector'])
        gota = A.math('LESS_THAN', vo.outputs['Distance'], 0.075)
        nzs = A.n('ShaderNodeTexNoise'); nzs.inputs['Scale'].default_value = 6.0; A.l(A.n('ShaderNodeTexCoord').outputs['Object'], nzs.inputs['Vector'])
        gota = A.math('MULTIPLY', A.math('MULTIPLY', gota, A.math('GREATER_THAN', nzs.outputs['Fac'], 0.56)), frente)
        cor_out = A.mix(A.math('MULTIPLY', gota, base_tecido), cor_out, J['respingos'])
    # --- costuras (linha dupla): lateral e interna da perna, bolso da frente, braguilha, pala de trás, bolso relógio
    lin_c = A._val(0.0)
    lado_cx = 0.061
    ang = A.math('ARCTAN2', A.math('SUBTRACT', Y, 0.03), A.math('SUBTRACT', ax, lado_cx))
    perna = A.math('LESS_THAN', Z, 0.66)
    for alvo_a in (0.0, np.pi):
        dd = A.math('MULTIPLY', A.math('ABSOLUTE', A.math('SUBTRACT', A.math('ABSOLUTE', ang), alvo_a)), 0.05)
        for off in (0.0012, 0.0050):
            lin_c = A.math('MAXIMUM', lin_c, A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', dd, off)), 0.00045), perna))
    def curva_bolso(f0):
        dx = A.math('DIVIDE', A.math('SUBTRACT', ax, 0.142), 0.056); dz = A.math('DIVIDE', A.math('SUBTRACT', Z, 0.835), 0.078)
        r = A.math('SQRT', A.math('ADD', A.math('MULTIPLY', dx, dx), A.math('MULTIPLY', dz, dz)))
        return A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', r, f0)), 0.009), frente),
                      A.math('MULTIPLY', A.math('LESS_THAN', ax, 0.142), A.math('LESS_THAN', Z, 0.794)))
    lin_c = A.math('MAXIMUM', lin_c, curva_bolso(1.0)); lin_c = A.math('MAXIMUM', lin_c, curva_bolso(1.09))
    jx = A.math('SUBTRACT', X, -0.002)
    jdx = A.math('DIVIDE', jx, 0.030); jdz = A.math('DIVIDE', A.math('SUBTRACT', Z, 0.775), 0.030)
    jr = A.math('SQRT', A.math('ADD', A.math('MULTIPLY', jdx, jdx), A.math('MULTIPLY', jdz, jdz)))
    jota = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', jr, 1.0)), 0.025),
                                     A.math('MULTIPLY', A.math('LESS_THAN', Z, 0.775), A.math('GREATER_THAN', jx, 0.0))), frente)
    reto = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', jx, 0.030)), 0.0005), faixa(Z, 0.775, 0.795)), frente)
    lin_c = A.math('MAXIMUM', lin_c, A.math('MAXIMUM', jota, reto))
    pala = A.math('SUBTRACT', 0.775, A.math('MULTIPLY', A.math('SUBTRACT', 0.13, A.math('MINIMUM', ax, 0.13)), 0.20))
    for off in (0.0, 0.0045):
        lin_c = A.math('MAXIMUM', lin_c, A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', Z, A.math('ADD', pala, off))), 0.00045), tras))
    traco = A.math('LESS_THAN', A.math('FRACT', A.math('DIVIDE', A.math('ADD', A.math('ADD', X, Y), Z), 0.0042)), 0.62)
    lin_c = A.math('MULTIPLY', lin_c, traco)
    cor_out = A.mix(lin_c, cor_out, J['linha'])
    # rebites de cobre nos cantos do bolso da frente
    rb = A._val(0.0)
    for (px, pz) in ((0.090, 0.828), (0.140, 0.760)):
        d2 = A.math('ADD', A.math('MULTIPLY', A.math('SUBTRACT', ax, px), A.math('SUBTRACT', ax, px)), A.math('MULTIPLY', A.math('SUBTRACT', Z, pz), A.math('SUBTRACT', Z, pz)))
        rb = A.math('MAXIMUM', rb, A.math('MULTIPLY', A.math('LESS_THAN', d2, 0.0035 ** 2), frente))
    cor_out = A.mix(rb, cor_out, J.get('rebite', lin('#B07A45')))
    return cor_out, A.math('MAXIMUM', lin_c, rb), rb


def material_assar(o, cfg):
    """Material procedural da peça (cfg: cores por tag, tecido, arte). Saídas: Base Color, Roughness, Metallic, Normal."""
    nome = 'assar_' + o.name
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree
    nt.nodes.clear(); A = N(nt)
    out = A.n('ShaderNodeOutputMaterial'); bsdf = A.n('ShaderNodeBsdfPrincipled'); A.l(bsdf.outputs[0], out.inputs[0])
    tc = A.n('ShaderNodeTexCoord'); obj = tc.outputs['Object']
    tag = A.n('ShaderNodeAttribute', attribute_name='peca', attribute_type='GEOMETRY').outputs['Fac']
    borda = A.n('ShaderNodeAttribute', attribute_name='borda', attribute_type='GEOMETRY').outputs['Fac']
    loc = A.n('ShaderNodeUVMap', uv_map='local').outputs['UV']
    sep = A.n('ShaderNodeSeparateXYZ'); A.l(obj, sep.inputs[0])
    # --- tecido: trama em caixa (escala 1 tile = cfg['tile'] m)
    esc = A.n('ShaderNodeVectorMath', operation='SCALE'); A.l(obj, esc.inputs[0]); esc.inputs['Scale'].default_value = 1.0 / cfg['tile']
    def img(arq, cor):
        t = A.n('ShaderNodeTexImage', projection='BOX', projection_blend=0.25)
        t.image = bpy.data.images.load(PH + cfg['tecido'] + '/' + arq, check_existing=True)
        t.image.colorspace_settings.name = 'sRGB' if cor else 'Non-Color'
        A.l(esc.outputs[0], t.inputs['Vector']); return t
    t_cor, t_nor, t_rug = img('cor.jpg', True), img('normal.jpg', False), img('rugosidade.jpg', False)
    lum = A.n('ShaderNodeRGBToBW'); A.l(t_cor.outputs['Color'], lum.inputs[0])
    var = A.math('MULTIPLY_ADD', lum.outputs[0], cfg.get('var', 0.55), 1 - cfg.get('var', 0.55) * 0.5)   # variação de fio
    # grão do tecido visível na resolução do jogo: ruído fino (2-3 mm) ±6% na cor e sarja diagonal leve
    gr = A.n('ShaderNodeTexNoise'); gr.inputs['Scale'].default_value = 380.0; gr.inputs['Detail'].default_value = 2.0; A.l(obj, gr.inputs['Vector'])
    sj = A.n('ShaderNodeTexWave', wave_type='BANDS', bands_direction='DIAGONAL'); sj.inputs['Scale'].default_value = 260.0
    sj.inputs['Distortion'].default_value = 1.5; A.l(obj, sj.inputs['Vector'])
    var = A.math('MULTIPLY', var, A.math('MULTIPLY_ADD', A.math('ADD', gr.outputs['Fac'], A.math('MULTIPLY', sj.outputs['Fac'], 0.5)), 0.08, 0.94))
    # --- cor por peça (tag)
    cor = cfg['cores'][0]; cor_out = None
    base = A.n('ShaderNodeMix', data_type='RGBA'); base.inputs[0].default_value = 0.0
    base.inputs[6].default_value = cor; base.inputs[7].default_value = cor; cor_out = base.outputs[2]
    for k, c in cfg['cores'].items():
        if k == 0: continue
        cor_out = A.mix(_cmp2(A, tag, k), cor_out, c)
    # sublimação (camisa de time): arte da frente/costas projetada chapada no torso; mangas pegam a faixa lateral da arte
    sb = cfg.get('sublim')
    if sb:
        x0, x1, z0, z1 = sb['caixa']; yc = sb.get('y_meio', 0.03)
        ax = A.math('ABSOLUTE', sep.outputs['X'])
        frente = A.math('LESS_THAN', sep.outputs['Y'], yc)
        manga = A.math('GREATER_THAN', ax, sb.get('x_manga', 0.19))
        def faixa(v, a, b, trava=True):
            r = A.n('ShaderNodeMapRange', clamp=trava); r.inputs['From Min'].default_value = a; r.inputs['From Max'].default_value = b
            A.l(v, r.inputs['Value']); return r.outputs['Result']
        vz = faixa(sep.outputs['Z'], z0, z1)
        u_f = faixa(sep.outputs['X'], x0, x1, False)                                     # frente: esquerda do boneco = esquerda da arte
        u_c = faixa(A.math('MULTIPLY', sep.outputs['X'], -1.0), x0, x1, False)           # costas: lida de trás
        u_m = A.math('MULTIPLY_ADD', faixa(ax, sb.get('x_manga', 0.19), 0.34), 0.16, 0.01)
        v_m = A.math('MULTIPLY_ADD', faixa(sep.outputs['Z'], 0.92, 1.20), 0.30, 0.38)
        def amostra(arq, u, v):
            cb = A.n('ShaderNodeCombineXYZ'); A.l(u, cb.inputs['X']); A.l(v, cb.inputs['Y'])
            ti = A.n('ShaderNodeTexImage', extension='MIRROR', interpolation='Cubic')
            ti.image = bpy.data.images.load(sb['dir'] + arq, check_existing=True); A.l(cb.outputs[0], ti.inputs['Vector']); return ti.outputs['Color']
        c_tronco = A.mix(frente, amostra(sb['costas'], u_c, vz), amostra(sb['frente'], u_f, vz))
        c_manga = A.mix(frente, amostra(sb['costas'], u_m, v_m), amostra(sb['frente'], u_m, v_m))
        c_sub = A.mix(manga, c_tronco, c_manga)
        for k in sb.get('tags', (0, 10)):
            cor_out = A.mix(_cmp2(A, tag, k), cor_out, c_sub)
    db = cfg.get('debrum')                   # 30/10: debrum pintado pela distância exata à borda (atributo 'debrum' da peça)
    if db:
        dbt = A.n('ShaderNodeAttribute', attribute_name='debrum', attribute_type='GEOMETRY').outputs['Fac']
        cor_out = A.mix(A.math('LESS_THAN', dbt, db['larg']), cor_out, db['cor'])
    li = cfg.get('listras_corpo')            # malha listrada: no tronco por altura; na manga em anéis em volta do braço
    if li:
        import camisa as _cm
        S, axv, _L = _cm.eixo_braco(1)
        axm = A.n('ShaderNodeCombineXYZ'); A.l(A.math('ABSOLUTE', sep.outputs['X']), axm.inputs['X'])
        A.l(sep.outputs['Y'], axm.inputs['Y']); A.l(sep.outputs['Z'], axm.inputs['Z'])
        rel = A.n('ShaderNodeVectorMath', operation='SUBTRACT'); A.l(axm.outputs[0], rel.inputs[0]); rel.inputs[1].default_value = tuple(float(c) for c in S)
        sv = A.n('ShaderNodeVectorMath', operation='DOT_PRODUCT'); A.l(rel.outputs[0], sv.inputs[0]); sv.inputs[1].default_value = tuple(float(c) for c in axv)
        man = A.math('GREATER_THAN', A.math('ABSOLUTE', sep.outputs['X']), li.get('x_manga', 0.185))
        zc = A.math('ADD', A.math('MULTIPLY', sep.outputs['Z'], A.math('SUBTRACT', 1.0, man)), A.math('MULTIPLY', sv.outputs['Value'], man))
        fase = A.math('FRACT', A.math('DIVIDE', A.math('SUBTRACT', zc, li.get('z0', 0.0)), li['periodo']))
        listra = A.math('LESS_THAN', fase, li['largura'] / li['periodo'])
        ok = A._val(0.0)
        for k in li.get('tags', (0, 10)): ok = A.math('MAXIMUM', ok, _cmp2(A, tag, k))
        cor_out = A.mix(A.math('MULTIPLY', listra, ok), cor_out, li['cor'])
    for e in cfg.get('estampas', []):      # logos/estampas com transparência, chapados na frente ou nas costas
        x0e, x1e, z0e, z1e = e['caixa']; costas = e.get('lado') == 'costas'; eixo = e.get('eixo', 'frente')
        xx = A.math('MULTIPLY', sep.outputs['X'], -1.0) if costas else sep.outputs['X']
        zz = sep.outputs['Z']
        if eixo == 'topo':                 # calçados: visto de cima, um logo em cada pé (x relativo ao centro do pé)
            sg = A.math('SUBTRACT', A.math('MULTIPLY', A.math('GREATER_THAN', sep.outputs['X'], 0.0), 2.0), 1.0)
            xx = A.math('MULTIPLY', A.math('SUBTRACT', sep.outputs['X'], A.math('MULTIPLY', sg, e.get('cx_pe', 0.066))), -1.0); zz = A.math('MULTIPLY', sep.outputs['Y'], -1.0)
        elif eixo == 'lado':               # calçados: na lateral (de fora e de dentro), u ao longo do pé
            xx = A.math('MULTIPLY', sep.outputs['Y'], -1.0)
        mu = A.n('ShaderNodeMapRange', clamp=False); mu.inputs['From Min'].default_value = x0e; mu.inputs['From Max'].default_value = x1e; A.l(xx, mu.inputs['Value'])
        mv = A.n('ShaderNodeMapRange', clamp=False); mv.inputs['From Min'].default_value = z0e; mv.inputs['From Max'].default_value = z1e; A.l(zz, mv.inputs['Value'])
        cb = A.n('ShaderNodeCombineXYZ'); A.l(mu.outputs['Result'], cb.inputs['X']); A.l(mv.outputs['Result'], cb.inputs['Y'])
        ti = A.n('ShaderNodeTexImage', extension='CLIP', interpolation='Cubic'); ti.image = bpy.data.images.load(e['arq'], check_existing=True)
        A.l(cb.outputs[0], ti.inputs['Vector'])
        if eixo == 'topo':
            lado = A.math('GREATER_THAN', sep.outputs['Z'], e.get('z_min', 0.010))
        elif eixo == 'lado':
            axe = A.math('ABSOLUTE', sep.outputs['X'])
            lado = A.math('MAXIMUM', A.math('GREATER_THAN', axe, 0.093), A.math('LESS_THAN', axe, 0.040))
        else:
            lado = A.math('GREATER_THAN' if costas else 'LESS_THAN', sep.outputs['Y'], e.get('y_meio', 0.03))
        ok = A._val(0.0)
        for k in e.get('tags', (0,)): ok = A.math('MAXIMUM', ok, _cmp2(A, tag, k))
        cor_out = A.mix(A.math('MULTIPLY', A.math('MULTIPLY', ti.outputs['Alpha'], lado), ok), cor_out, ti.outputs['Color'])
    segs = []
    for v_ in cfg.get('vivos', []):
        if len(v_) == 3: segs += [(v_[0][i], v_[0][i + 1], v_[1], v_[2]) for i in range(len(v_[0]) - 1)]
        else: segs.append(v_)
    for (a, b, raio, cv) in segs:   # vivo/filete 3D (ex.: costura do ombro), espelhado em x
        px = A.n('ShaderNodeCombineXYZ'); A.l(A.math('ABSOLUTE', sep.outputs['X']), px.inputs['X'])
        A.l(sep.outputs['Y'], px.inputs['Y']); A.l(sep.outputs['Z'], px.inputs['Z'])
        ab = [b[i] - a[i] for i in range(3)]; L2 = sum(c * c for c in ab)
        pa = A.n('ShaderNodeVectorMath', operation='SUBTRACT'); A.l(px.outputs[0], pa.inputs[0]); pa.inputs[1].default_value = a
        dt_ = A.n('ShaderNodeVectorMath', operation='DOT_PRODUCT'); A.l(pa.outputs[0], dt_.inputs[0]); dt_.inputs[1].default_value = tuple(c / L2 for c in ab)
        tt = A.math('MINIMUM', A.math('MAXIMUM', dt_.outputs['Value'], 0.0), 1.0)
        sc = A.n('ShaderNodeVectorMath', operation='SCALE'); sc.inputs[0].default_value = ab; A.l(tt, sc.inputs['Scale'])
        q = A.n('ShaderNodeVectorMath', operation='SUBTRACT'); A.l(pa.outputs[0], q.inputs[0]); A.l(sc.outputs[0], q.inputs[1])
        ln = A.n('ShaderNodeVectorMath', operation='LENGTH'); A.l(q.outputs[0], ln.inputs[0])
        cor_out = A.mix(A.math('MULTIPLY', A.math('LESS_THAN', ln.outputs['Value'], raio), _cmp2(A, tag, 0)), cor_out, cv)
    pl = cfg.get('painel_lateral')          # faixa lateral de outra cor na perna (dry fit), do cós à barra
    if pl:
        lat = A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', sep.outputs['Y'], pl.get('y', 0.025))), pl['meia']),
                     A.math('GREATER_THAN', A.math('ABSOLUTE', sep.outputs['X']), 0.085))
        cor_out = A.mix(A.math('MULTIPLY', lat, _cmp2(A, tag, 0)), cor_out, pl['cor'])
    ba = cfg.get('borda_aba')               # vivo na borda da aba (refletivo/contraste): faixa perto da quina da aba
    if ba:
        cor_out = A.mix(A.math('MULTIPLY', A.math('LESS_THAN', borda, ba['larg']), _cmp2(A, tag, 13)), cor_out, ba['cor'])
    tn = cfg.get('tenis')                   # painéis sobrepostos do tênis (estilo dunk/court): biqueira com faixa baixa,
    if tn:                                  # tira dos ilhoses, calcanhar, (lateral) — bordas levemente onduladas
        Xs, Ys, Zs = sep.outputs['X'], sep.outputs['Y'], sep.outputs['Z']
        axs = A.math('ABSOLUTE', Xs); cab = _cmp2(A, tag, 0)
        ond = A.n('ShaderNodeTexNoise'); ond.inputs['Scale'].default_value = 25.0; A.l(A.n('ShaderNodeTexCoord').outputs['Object'], ond.inputs['Vector'])
        o_ = A.math('MULTIPLY', A.math('SUBTRACT', ond.outputs['Fac'], 0.5), 0.004)
        pan = A._val(0.0)
        if tn.get('biqueira', True):
            # biqueira + faixa baixa numa curva só: a borda sobe suave da faixa (2,6 cm) até cobrir a ponta
            sub = A.math('MAXIMUM', A.math('MINIMUM', A.math('DIVIDE', A.math('SUBTRACT', -0.105, Ys), 0.050), 1.0), 0.0)
            sub = A.math('MULTIPLY', A.math('MULTIPLY', sub, sub), A.math('SUBTRACT', 3.0, A.math('MULTIPLY', sub, 2.0)))
            lim = A.math('ADD', A.math('MULTIPLY_ADD', sub, 0.060, 0.026), o_)
            bq = A.math('MULTIPLY', A.math('LESS_THAN', Zs, lim), A.math('LESS_THAN', A.math('SUBTRACT', Ys, A.math('MULTIPLY', A.math('MAXIMUM', A.math('SUBTRACT', 0.026, Zs), 0.0), 2.0)), 0.046))
            pan = A.math('MAXIMUM', pan, bq)
        if tn.get('ilhoses', True):
            il = A.math('MULTIPLY', A.math('MULTIPLY', A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', axs, 0.066)), 0.031),
                                           A.math('GREATER_THAN', Zs, 0.058)),
                        A.math('MULTIPLY', A.math('GREATER_THAN', Ys, -0.138), A.math('LESS_THAN', Ys, -0.004)))
            pan = A.math('MAXIMUM', pan, il)
        if tn.get('calcanhar_coord', False):   # (o calcanhar agora é a peça 4 da malha do catálogo)
            hz = A.math('MAXIMUM', A.math('SUBTRACT', Zs, 0.026), 0.0)
            pan = A.math('MAXIMUM', pan, A.math('GREATER_THAN', A.math('ADD', Ys, o_), A.math('ADD', 0.040, A.math('MULTIPLY', A.math('MULTIPLY', hz, hz), 9.0))))
        if tn.get('lateral'):
            pan = A.math('MAXIMUM', pan, A.math('MULTIPLY', A.math('GREATER_THAN', Ys, -0.062), A.math('LESS_THAN', Ys, 0.046)))
        cor_out = A.mix(A.math('MULTIPLY', pan, cab), cor_out, tn['painel'])
        # a borda da sola do catálogo é serrilhada: o pé do cabedal (até 1,9 cm, linha reta e lisa) leva a cor da sola
        pe_ = A.math('MULTIPLY', A.math('LESS_THAN', Zs, 0.0175),
                     A.math('MAXIMUM', cab, A.math('MAXIMUM', _cmp2(A, tag, 4), _cmp2(A, tag, 1))))
        # (29/10: o cabedal agora termina reto em 2 cm, dentro do anel da sola — nada a pintar)
        if tn.get('faixa_sola'):
            cor_out = A.mix(A.math('MULTIPLY', A.math('LESS_THAN', Zs, -0.012), _cmp2(A, tag, 1)), cor_out, tn['faixa_sola'])
    if cfg.get('jeans'):
        cor_out, _linhas_j, _rebite_j = _jeans(A, sep, tag, cor_out, cfg['jeans'])
    lp = cfg.get('listras_punho')            # listras da ribana do punho (distância até a boca da manga)
    if lp:
        lst = A._val(0.0)
        for a, b in lp['faixas']:
            lst = A.math('MAXIMUM', lst, A.math('MULTIPLY', A.math('GREATER_THAN', borda, a), A.math('LESS_THAN', borda, b)))
        cor_out = A.mix(A.math('MULTIPLY', lst, _cmp2(A, tag, 11)), cor_out, lp['cor'])
    # artes (etiqueta / escudo) por coordenadas do objeto
    for (k, arq, x0, w, z0, h) in cfg.get('artes', []):
        mu = A.n('ShaderNodeMapRange', clamp=True); mu.inputs['From Min'].default_value = x0; mu.inputs['From Max'].default_value = x0 + w
        mv = A.n('ShaderNodeMapRange', clamp=True); mv.inputs['From Min'].default_value = z0; mv.inputs['From Max'].default_value = z0 + h
        A.l(sep.outputs['X'], mu.inputs['Value']); A.l(sep.outputs['Z'], mv.inputs['Value'])
        cb = A.n('ShaderNodeCombineXYZ'); A.l(mu.outputs['Result'], cb.inputs['X']); A.l(mv.outputs['Result'], cb.inputs['Y'])
        ti = A.n('ShaderNodeTexImage', extension='EXTEND'); ti.image = bpy.data.images.load(ARTE + arq, check_existing=True); ti.image.reload()
        A.l(cb.outputs[0], ti.inputs['Vector'])
        cor_out = A.mix(_cmp(A, tag, k), cor_out, ti.outputs['Color'])
    # pesponto: linha a 4 mm de toda costura, tracejada (2,4 mm de ponto, 1,6 mm de vão)
    banda = A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', borda, 0.004)), 0.00045)
    traco = A.math('LESS_THAN', A.math('FRACT', A.math('DIVIDE', A.math('ADD', A.math('ADD', sep.outputs['X'], sep.outputs['Y']), sep.outputs['Z']), 0.004)), 0.6)
    pesp = A.math('MULTIPLY', A.math('MULTIPLY', banda, traco), cfg.get('pesponto', 1.0))
    for k in cfg.get('sem_pesponto', []):
        pesp = A.math('MULTIPLY', pesp, A.math('SUBTRACT', 1.0, _cmp(A, tag, k)))
    cor_linha = cfg.get('linha', cfg['cores'][0])
    cor_var = A.n('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); cor_var.inputs[0].default_value = 1.0
    A.l(cor_out, cor_var.inputs[6]); vv = A.n('ShaderNodeCombineColor'); A.l(var, vv.inputs[0]); A.l(var, vv.inputs[1]); A.l(var, vv.inputs[2])
    A.l(vv.outputs[0], cor_var.inputs[7])
    final = A.mix(pesp, cor_var.outputs[2], cor_linha)
    A.l(final, bsdf.inputs['Base Color'])
    # --- rugosidade e metal por peça
    rug = A.math('MULTIPLY_ADD', t_rug.outputs['Color'], 0.25, cfg['rug'][0] - 0.12)
    met = A._val(0.0)
    for k, r in cfg['rug'].items():
        if k == 0: continue
        rug = _sel(A, _cmp(A, tag, k), rug, r)
    for k, mt in cfg.get('metal', {}).items():
        met = _sel(A, _cmp(A, tag, k), met, mt)
    A.l(rug, bsdf.inputs['Roughness']); A.l(met, bsdf.inputs['Metallic'])
    # --- normal: trama + vinco do pesponto + relevo de botão (anéis) + trança do cordão
    nm = A.n('ShaderNodeNormalMap', space='TANGENT', uv_map='map1'); nm.inputs['Strength'].default_value = cfg.get('forca_trama', 0.8)
    A.l(t_nor.outputs['Color'], nm.inputs['Color'])
    alt = A.math('MULTIPLY', pesp, -1.0)
    sepl = A.n('ShaderNodeSeparateXYZ'); A.l(loc, sepl.inputs[0])
    if 7 in cfg['cores']:     # botão: aro + emblema em anéis
        du = A.math('SUBTRACT', sepl.outputs['X'], 0.5); dv = A.math('SUBTRACT', sepl.outputs['Y'], 0.5)
        r = A.math('SQRT', A.math('ADD', A.math('MULTIPLY', du, du), A.math('MULTIPLY', dv, dv)))
        aneis = A.math('MULTIPLY', A.math('SINE', A.math('MULTIPLY', r, 60.0)), 0.5)
        alt = A.math('ADD', alt, A.math('MULTIPLY', aneis, _cmp(A, tag, 7)))
    if 8 in cfg['cores']:     # cordão trançado: espiral ao longo do tubo
        tr = A.math('SINE', A.math('MULTIPLY', A.math('ADD', A.math('MULTIPLY', sepl.outputs['X'], 180.0), sepl.outputs['Y']), 6.2832))
        alt = A.math('ADD', alt, A.math('MULTIPLY', tr, _cmp(A, tag, 8)))
    # rugas leves do pano (escala de 3-6 cm), mais fortes nas peças grandes
    ru = A.n('ShaderNodeTexNoise'); ru.inputs['Scale'].default_value = cfg.get('rugas_escala', 22.0); ru.inputs['Detail'].default_value = 3.0
    ru.inputs['Distortion'].default_value = 0.6; A.l(obj, ru.inputs['Vector'])
    alt = A.math('ADD', alt, A.math('MULTIPLY', ru.outputs['Fac'], cfg.get('rugas', 0.8)))
    cn = cfg.get('canelado')             # ribana/tricô canelado: no tronco nervuras em pé, na manga ao longo do braço
    if cn:
        man = A.math('GREATER_THAN', A.math('ABSOLUTE', sep.outputs['X']), 0.19)
        coord = A.math('ADD', A.math('MULTIPLY', sep.outputs['X'], A.math('SUBTRACT', 1.0, man)),
                       A.math('MULTIPLY', A.math('ADD', sep.outputs['Z'], A.math('MULTIPLY', sep.outputs['Y'], 0.7)), man))
        onda = A.math('SINE', A.math('MULTIPLY', coord, 6.2832 / cn['passo']))
        mk_ = A._val(0.0)
        for k in cn['tags']: mk_ = A.math('MAXIMUM', mk_, _cmp2(A, tag, k))
        alt = A.math('ADD', alt, A.math('MULTIPLY', A.math('MULTIPLY', onda, mk_), cn.get('forca', 0.6)))
    # boné: pesponto dos dois lados de cada costura de gomo (60°) e fileiras concêntricas na aba (peça 13)
    if cfg.get('bone'):
        cx, cy = 0.0, 0.039
        dx = A.math('SUBTRACT', sep.outputs['X'], cx); dy = A.math('SUBTRACT', sep.outputs['Y'], cy)
        ang = A.math('ARCTAN2', dx, A.math('MULTIPLY', dy, -1.0))                       # 0 = frente
        raio = A.math('SQRT', A.math('ADD', A.math('MULTIPLY', dx, dx), A.math('MULTIPLY', dy, dy)))
        setor = A.math('PINGPONG', A.math('ADD', ang, math.pi / 6), math.pi / 6)        # 0 na costura
        dist_c = A.math('MULTIPLY', setor, raio)                                          # m até a costura
        linha_g = A.math('LESS_THAN', A.math('ABSOLUTE', A.math('SUBTRACT', dist_c, 0.0028)), 0.00045)
        linha_g = A.math('MULTIPLY', linha_g, A.math('SUBTRACT', 1.0, _cmp2(A, tag, 13)))
        aba_l = A.math('LESS_THAN', A.math('PINGPONG', A.math('ADD', borda, 0.0015), 0.0025), 0.00045)   # fileiras paralelas à borda da aba
        aba_l = A.math('MULTIPLY', aba_l, A.math('LESS_THAN', borda, 0.024))
        aba_l = A.math('MULTIPLY', aba_l, _cmp2(A, tag, 13))
        extra = A.math('MULTIPLY', A.math('MAXIMUM', linha_g, aba_l), traco)
        pesp2 = A.math('MAXIMUM', pesp, extra)
        final = A.mix(pesp2, cor_var.outputs[2], cor_linha); A.l(final, bsdf.inputs['Base Color'])
        alt = A.math('SUBTRACT', alt, extra)
    bump = A.n('ShaderNodeBump'); bump.inputs['Strength'].default_value = 1.0; bump.inputs['Distance'].default_value = 0.0016
    A.l(alt, bump.inputs['Height']); A.l(nm.outputs['Normal'], bump.inputs['Normal'])
    A.l(bump.outputs['Normal'], bsdf.inputs['Normal'])
    # máscara RGBA (saída extra para assar por emissão)
    return m, final, rug, met


def _cmp(A, tag, k):
    return _cmp2(A, tag, k)


def _cmp2(A, tag, k):
    no = A.nt.nodes.new('ShaderNodeMath'); no.operation = 'COMPARE'; A.l(tag, no.inputs[0])
    no.inputs[1].default_value = float(k); no.inputs[2].default_value = 0.1
    return no.outputs[0]


def _sel(A, f, a, b):
    """f ? b : a (escalares)."""
    no = A.nt.nodes.new('ShaderNodeMix'); no.data_type = 'FLOAT'; A.l(f, no.inputs[0])
    for sock, x in ((no.inputs[2], a), (no.inputs[3], b)):
        if isinstance(x, (int, float)): sock.default_value = x
        else: A.l(x, sock)
    return no.outputs[0]


# ---------------------------------------------------------------- assar
def assar(o, m, final, rug, met, cfg):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 8
    sc.render.bake.margin = 8; sc.render.bake.use_selected_to_active = False
    o.data.materials.clear(); o.data.materials.append(m)
    nt = m.node_tree
    alvo = nt.nodes.new('ShaderNodeTexImage'); nt.nodes.active = alvo
    for ob in bpy.context.view_layer.objects: ob.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
    saida = {}
    def img(nome, cor):
        im = bpy.data.images.get(nome)
        if im: bpy.data.images.remove(im)
        im = bpy.data.images.new(nome, RES, RES, alpha=True, float_buffer=False)
        im.colorspace_settings.name = 'sRGB' if cor else 'Non-Color'
        alvo.image = im; return im
    out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]; bsdf = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    # normal (tangente, OpenGL)
    im = img(o.name + '_nor', False)
    bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', normal_r='POS_X', normal_g='POS_Y', normal_b='POS_Z', use_clear=True); saida['nor'] = im
    # rugosidade e metal por emissão
    em = nt.nodes.new('ShaderNodeEmission'); nt.links.new(em.outputs[0], out.inputs[0])
    # cor também por emissão: o bake DIFFUSE/COLOR sai preto onde metal = 1 (botões, cordão)
    for chave, fonte in (('cor', final), ('rug', rug), ('met', met)):
        im = img(o.name + '_' + chave, chave == 'cor')
        nt.links.new(fonte, em.inputs['Color']); bpy.ops.object.bake(type='EMIT', use_clear=True); saida[chave] = im
    # máscara: R = faixas/etiquetas, G = metal (preto = tecido)
    mk = nt.nodes.new('ShaderNodeCombineColor')
    tag = [n for n in nt.nodes if n.type == 'ATTRIBUTE' and n.attribute_name == 'peca'][0].outputs['Fac']
    A = N(nt)
    rr = A._val(0.0)
    for k in cfg.get('mascara_r', []): rr = A.math('MAXIMUM', rr, _cmp2(A, tag, k))
    gg = A._val(0.0)
    for k in cfg.get('mascara_g', []): gg = A.math('MAXIMUM', gg, _cmp2(A, tag, k))
    nt.links.new(rr, mk.inputs[0]); nt.links.new(gg, mk.inputs[1]); nt.links.new(mk.outputs[0], em.inputs['Color'])
    im = img(o.name + '_mask', False); bpy.ops.object.bake(type='EMIT', use_clear=True); saida['mask'] = im
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    return saida


def gravar(o, s, cfg):
    """Monta os 4 PNGs no padrão Genies e devolve os caminhos."""
    def px(im): return np.array(im.pixels[:], dtype=np.float32).reshape(RES, RES, 4)
    cor, nor, rug, met, mk = px(s['cor']), px(s['nor']), px(s['rug']), px(s['met']), px(s['mask'])
    nome = o.name
    def salvar(arr, arq, cor_srgb):
        im = bpy.data.images.get(arq)
        if im is not None and tuple(im.size) != (RES, RES):   # imagem quebrada (ex.: disco cheio no meio do salvar)
            bpy.data.images.remove(im); im = None
        im = im or bpy.data.images.new(arq, RES, RES, alpha=True)
        im.colorspace_settings.name = 'sRGB' if cor_srgb else 'Non-Color'
        im.pixels.foreach_set(np.clip(arr, 0, 1).ravel()); im.filepath_raw = f"{TEX}/{arq}.png"; im.file_format = 'PNG'; im.save()
        return im
    a = cor.copy(); a[..., 3] = 1.0; c_alb = salvar(a, nome + '_AlbedoTransparency', True)
    n = nor.copy(); n[..., 3] = 1.0; c_nor = salvar(n, nome + '_Normal', False)
    ms = np.zeros_like(cor); ms[..., 0] = met[..., 0]; ms[..., 1] = met[..., 0]; ms[..., 2] = met[..., 0]; ms[..., 3] = 1.0 - rug[..., 0]
    c_ms = salvar(ms, nome + '_MetallicSmoothness', False)
    mm = np.zeros_like(cor); mm[..., 0] = mk[..., 0]; mm[..., 1] = mk[..., 1]; mm[..., 3] = 1.0 - np.maximum(mk[..., 0], mk[..., 1]) * 0
    c_mk = salvar(mm, nome + '_RGBAMask', True)
    return c_alb, c_nor, c_ms


def material_final(o, alb, nor, ms):
    """Um material só (Genies): cor, normal OpenGL e metal/lisura — o que o Unity vai usar."""
    nome = 'F_' + o.name
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    A = N(nt); out = A.n('ShaderNodeOutputMaterial'); b = A.n('ShaderNodeBsdfPrincipled'); A.l(b.outputs[0], out.inputs[0])
    uv = A.n('ShaderNodeUVMap', uv_map='map1')
    def ti(im, cor):
        t = A.n('ShaderNodeTexImage'); t.image = im; im.colorspace_settings.name = 'sRGB' if cor else 'Non-Color'; A.l(uv.outputs[0], t.inputs['Vector']); return t
    ta, tn, tm = ti(alb, True), ti(nor, False), ti(ms, False)
    A.l(ta.outputs['Color'], b.inputs['Base Color'])
    nm = A.n('ShaderNodeNormalMap', uv_map='map1'); A.l(tn.outputs['Color'], nm.inputs['Color']); A.l(nm.outputs['Normal'], b.inputs['Normal'])
    sp = A.n('ShaderNodeSeparateColor'); A.l(tm.outputs['Color'], sp.inputs[0]); A.l(sp.outputs[0], b.inputs['Metallic'])
    inv = A.math('SUBTRACT', 1.0, tm.outputs['Alpha']); A.l(inv, b.inputs['Roughness'])
    m.use_backface_culling = False
    o.data.materials.clear(); o.data.materials.append(m)
    for p in o.data.polygons: p.material_index = 0


def fazer(nome, cfg):
    o = bpy.data.objects[nome]
    for c in o.users_collection:                     # assar exige a peça visível
        lc = bpy.context.view_layer.layer_collection.children.get(c.name)
        if lc: lc.hide_viewport = False; lc.exclude = False
    o.hide_viewport = False; o.hide_render = False; o.hide_set(False)
    uv_map1(o); atributo_borda(o)
    m, final, rug, met = material_assar(o, cfg)
    s = assar(o, m, final, rug, met, cfg)
    alb, nor, ms = gravar(o, s, cfg)
    material_final(o, alb, nor, ms)
    print(nome, 'ok', len(o.data.polygons), 'faces')


LARANJA, LARANJA_BONE, LIMAO, PRATA = lin('#E2551A'), lin('#EE7A1C'), lin('#C9EC1A'), lin('#A9ACAE')
AZUL, METAL = lin('#1C2438'), lin('#C9CBCE')
GARI_CAMISA = dict(tecido='stretch_poplin', tile=0.32, var=0.75, cores={0: LARANJA, 1: LARANJA, 2: LIMAO, 9: LARANJA, 10: LARANJA, 11: LARANJA, 12: PRATA},
                   rug={0: 0.86, 2: 0.55, 12: 0.52}, metal={12: 0.0}, linha=lin('#C94A14'), sem_pesponto=[2, 12],
                   mascara_r=[2, 12])
GARI_CALCA = dict(GARI_CAMISA, cores={0: LARANJA, 2: LIMAO, 3: LARANJA, 4: LARANJA, 10: LARANJA, 12: PRATA})
GARI_BONE = dict(GARI_CAMISA, cores={0: LARANJA_BONE, 10: LARANJA_BONE, 13: LARANJA_BONE}, linha=lin('#D2661A'), bone=True, rugas=0.3)
POL_CAMISA = dict(tecido='bi_stretch', tile=0.32, var=0.75,
                  cores={0: AZUL, 1: AZUL, 3: AZUL, 4: AZUL, 5: AZUL, 6: AZUL, 7: METAL, 8: METAL, 9: AZUL, 10: AZUL, 11: AZUL},
                  rug={0: 0.84, 6: 0.75, 7: 0.28, 8: 0.36}, metal={7: 1.0, 8: 0.9}, linha=lin('#151B2B'), sem_pesponto=[6, 7, 8],
                  artes=[(6, 'etiqueta_police.png', -0.100, 0.067, 1.022, 0.037)], mascara_r=[6], mascara_g=[7, 8])
POL_CALCA = dict(POL_CAMISA, cores={0: AZUL, 3: AZUL, 4: AZUL, 10: AZUL}, artes=[])
POL_BONE = dict(POL_CAMISA, bone=True, rugas=0.3, cores={0: AZUL, 6: AZUL, 10: AZUL, 13: AZUL}, artes=[(6, 'escudo_police.png', -0.030, 0.060, 1.436, 0.058)])


# ---- camisas de time (Jotaz, arte própria gerada) — 29/10
QA = RAIZ + "/Roupas/Quebrada/arte/"
PRETO = lin('#151515'); BRANCO = lin('#EDEDED'); VERMELHO = lin('#B3121B')
def _jz(n, gola, punho, listras=None, cor_listra=BRANCO):
    c = dict(tecido='waffle_pique_cotton', tile=0.06, var=0.25, forca_trama=0.55, rugas=0.35,
             cores={0: PRETO, 9: gola, 10: PRETO, 11: punho}, rug={0: 0.62, 9: 0.80, 11: 0.80},
             linha=lin('#202020'), pesponto=0.0, sem_pesponto=[0, 9, 10, 11],
             sublim=dict(dir=QA, frente=f'J{n}_frente.png', costas=f'J{n}_costas.png', caixa=(-0.172, 0.172, 0.640, 1.150), tags=(0, 10)))
    if listras: c['listras_punho'] = dict(faixas=listras, cor=cor_listra)
    return c
VERDE_NEON = lin('#7CE12B'); DOURADO = lin('#C99A3C')
# 29/10: J2/J3/J4 (moto) reprovadas por ele ("moto e pipa não combinam") -> J7 pipeiros, J8 pipeiro na laje, J9 sonho da quebrada
JZ = {1: _jz(1, PRETO, PRETO), 5: _jz(5, PRETO, PRETO), 6: _jz(6, PRETO, PRETO, [(0.004, 0.007), (0.010, 0.013)]),
      7: _jz(7, PRETO, PRETO, [(0.006, 0.010)]), 8: _jz(8, PRETO, VERDE_NEON, [(0.005, 0.008), (0.011, 0.014)], PRETO),
      9: _jz(9, PRETO, PRETO, [(0.005, 0.008), (0.011, 0.014)], DOURADO)}


# ---- camisetas da Quebrada Store (29/10): corte básico slim e polo; logos trocados pelo Reelo Wear (mesma cor e lugar)
QL = RAIZ + "/Roupas/Quebrada/logos/"
def _qs(base, gola=None, punho=None, tecido='cotton_jersey', tile=0.05, **kw):
    c = dict(tecido=tecido, tile=tile, var=0.30, forca_trama=0.5, rugas=0.45,
             cores={0: base, 9: gola or base, 10: base, 11: punho or base, 1: base, 7: base}, rug={0: 0.80, 9: 0.84, 11: 0.84, 7: 0.45},
             linha=base, pesponto=0.6, sem_pesponto=[9, 7])
    c.update(kw); return c
def _est(arq, cx, cz, larg, prop, **kw):
    return dict(arq=QL + arq, caixa=(cx - larg / 2, cx + larg / 2, cz - larg * prop / 2, cz + larg * prop / 2), **kw)
QS = {
    1: _qs(lin('#E2E1D8'), lin('#DCDAD0'), listras_corpo=dict(periodo=0.012, largura=0.0035, cor=lin('#8C9DB5'), z0=0.640, tags=(0, 10, 11))),
    2: _qs(lin('#0D1016'), listras_corpo=dict(periodo=0.0090, largura=0.0028, cor=lin('#D0D3D2'), z0=0.640, tags=(0, 10, 11))),
    3: _qs(lin('#121212'), estampas=[_est('Q3_peito.png', 0.0, 1.010, 0.215, 0.253)]),
    4: _qs(lin('#C6D4DC'), estampas=[_est('Q4_peito.png', 0.0, 0.985, 0.200, 0.854), _est('Q4_coroa_peq.png', -0.072, 1.085, 0.030, 0.600)]),
    5: _qs(lin('#0E2A6E'), estampas=[_est('Q5_coroa.png', -0.070, 1.060, 0.038, 0.600), _est('Q5_motorsport.png', 0.072, 1.050, 0.030, 1.242)],
           vivos=[((0.060, 0.034, 1.168), (0.205, 0.034, 1.112), 0.0026, lin('#B4232C')), ((0.060, 0.046, 1.166), (0.205, 0.046, 1.110), 0.0018, lin('#E5E6E6'))]),
    6: _qs(lin('#E3E3DB'), tecido='waffle_pique_cotton', tile=0.035, cores={0: lin('#E3E3DB'), 1: lin('#E3E3DB'), 7: lin('#E8E6DC'), 9: lin('#E3E3DB'), 10: lin('#E3E3DB'), 11: lin('#E3E3DB')},
           estampas=[_est('Q6_peito.png', 0.075, 1.030, 0.050, 0.538)]),
}


# ---- moletons da Quebrada Store (29/10)
def _ml(base, tecido='knitted_fleece', tile=0.06, rib=(9, 11, 12), **kw):
    c = dict(tecido=tecido, tile=tile, var=0.30, forca_trama=0.5, rugas=0.6,
             cores={0: base, 1: base, 3: base, 4: base, 9: base, 11: base, 12: base, 7: lin('#B9BCC0'), 8: base},
             rug={0: 0.86, 9: 0.88, 11: 0.88, 12: 0.88, 7: 0.30, 8: 0.80}, metal={7: 1.0},
             linha=base, pesponto=0.5, sem_pesponto=[7, 8], canelado=dict(passo=0.0032, tags=rib, forca=0.7))
    for k, v in kw.items():
        if k == 'cores': c['cores'].update(v)
        else: c[k] = v
    return c
ML = {
    1: _ml(lin('#121214'), cores={1: lin('#121214')}),
    2: _ml(lin('#101012'), tecido='jersey_melange', tile=0.05, rib=(0, 9, 11, 12), rugas=0.35),
    3: _ml(lin('#C9CDD1'), tecido='terlenka', tile=0.10, rug={0: 0.55, 9: 0.88, 11: 0.88, 12: 0.88, 7: 0.30, 4: 0.55}, rugas=0.9),
    4: _ml(lin('#9A9B9D'), tecido='jogging_melange', tile=0.08, estampas=[_est('M4_peito.png', 0.078, 1.040, 0.060, 322 / 2826)]),
    5: _ml(lin('#141B33'), rib=(11, 12), cores={8: lin('#EDEDED'), 7: lin('#3A3D42')}, estampas=[_est('M5_coroa.png', 0.078, 1.035, 0.030, 0.600)]),
    6: _ml(lin('#B5121B'), rib=(11, 12), estampas=[_est('M6_escudo.png', 0.0, 0.985, 0.110, 1.300), _est('M6_coroa_manga.png', -0.360, 0.955, 0.024, 0.600)]),
}


# ---- calças jeans skinny da Quebrada Store (29/10) — cores medidas nas fotos
def _jn(base, linha, **kw):
    c = dict(tecido='denim_fabric_03', tile=0.10, var=0.45, forca_trama=0.9, rugas=0.8,
             cores={0: base, 3: base, 4: base, 5: base, 10: base, 7: lin('#8C8F93')},
             rug={0: 0.88, 7: 0.35}, metal={7: 1.0}, linha=linha, pesponto=1.0, sem_pesponto=[7],
             jeans=dict(linha=linha, **kw))
    return c
JN = {
    1: _jn(lin('#141414'), lin('#3C3C3C')),
    2: _jn(lin('#A9B0B2'), lin('#D9D9D2'), lavagem=dict(clara=lin('#CBD2D4'), escura=lin('#80878A'), escala=14.0, limiar=0.55, forca=1.6),
           desbota=dict(cor=lin('#CFD5D6'), forca=0.7), rasgos=[(0.070, 0.560, 0.030, 0.022), (-0.060, 0.400, 0.034, 0.020), (-0.072, 0.600, 0.022, 0.016)]),
    3: _jn(lin('#3D5270'), lin('#C9923F'), desbota=dict(cor=lin('#9AACBF'), forca=1.0, bigodes=0.8),
           rasgos=[(0.068, 0.585, 0.040, 0.060), (0.064, 0.505, 0.030, 0.030), (-0.066, 0.570, 0.036, 0.050), (-0.062, 0.390, 0.026, 0.020)],
           fundo_rasgo=lin('#2A3446')),
    4: _jn(lin('#202022'), lin('#46464A'), respingos=lin('#D8D4CF'),
           rasgos=[(0.066, 0.560, 0.034, 0.020), (-0.064, 0.420, 0.032, 0.022), (0.060, 0.330, 0.028, 0.018)]),
    5: _jn(lin('#7E8486'), lin('#D8DDDD'), lavagem=dict(clara=lin('#D3D8D8'), escura=lin('#3F4548'), escala=16.0, limiar=0.48, forca=2.6, distorce=0.6, alongar=0.22),
           # 29/10: ele não quer remendo — rasgos iguais aos das outras calças
           rasgos=[(0.066, 0.590, 0.036, 0.034), (0.062, 0.470, 0.032, 0.030), (0.060, 0.340, 0.030, 0.026), (-0.066, 0.570, 0.034, 0.036), (-0.062, 0.400, 0.028, 0.024)]),
    6: _jn(lin('#A3A29D'), lin('#D5D4CF'), lavagem=dict(clara=lin('#CDCCC7'), escura=lin('#6E6D68'), escala=55.0, limiar=0.50, forca=2.0, distorce=0.5),
           rasgos=[(0.064, 0.520, 0.020, 0.012), (-0.062, 0.430, 0.022, 0.012), (0.060, 0.300, 0.018, 0.010)]),
}


# ---- bermudas da Quebrada Store (29/10)
def _bm(base, cordao, tecido, tile, **kw):
    c = dict(tecido=tecido, tile=tile, var=0.30, forca_trama=0.5, rugas=0.7,
             cores={0: base, 3: base, 10: base, 8: cordao, 7: lin('#2A2A2A')},
             rug={0: 0.80, 3: 0.85, 8: 0.85, 7: 0.45}, linha=base, pesponto=0.5, sem_pesponto=[7, 8],
             canelado=dict(passo=0.0045, tags=(3,), forca=0.9))
    c.update(kw); return c
BM = {
    1: _jn(lin('#5F7283'), lin('#C9923F'), lavagem=dict(clara=lin('#A9B7C0'), escura=lin('#344251'), escala=14.0, limiar=0.52, forca=1.8, distorce=0.8),
           desbota=dict(cor=lin('#B1BDC3'), forca=0.9, bigodes=0.6), respingos=lin('#E4E2DC'),
           rasgos=[(0.070, 0.560, 0.044, 0.050), (-0.066, 0.530, 0.050, 0.060), (0.060, 0.470, 0.030, 0.024), (-0.072, 0.650, 0.020, 0.014)],
           fundo_rasgo=lin('#2A3446')),
    2: _bm(lin('#1C1D1F'), lin('#E8E6DE'), 'terlenka', 0.10, rug={0: 0.55, 3: 0.85, 8: 0.85, 7: 0.45},
           estampas=[_est('B_coroa_branca.png', 0.085, 0.500, 0.030, 0.600)]),
    3: _bm(lin('#7F8382'), lin('#1C1E1E'), 'jogging_melange', 0.08, estampas=[_est('B_coroa_preta.png', 0.082, 0.490, 0.030, 0.600)]),
    4: _bm(lin('#1F2C3C'), lin('#1F2C3C'), 'terlenka', 0.06, rug={0: 0.50, 3: 0.85, 8: 0.85, 7: 0.45},
           painel_lateral=dict(meia=0.022, cor=lin('#6E8FB9')), estampas=[_est('B_coroa_branca.png', 0.078, 0.495, 0.032, 0.600)]),
    5: _bm(lin('#2E2D2E'), lin('#2E2D2E'), 'terlenka', 0.10, rug={0: 0.55, 3: 0.85, 8: 0.85, 7: 0.45},
           estampas=[_est('B5_letreiro.png', 0.068, 0.490, 0.090, 0.1134)]),
    6: _bm(lin('#202233'), lin('#C9C6BB'), 'rough_linen', 0.08, rug={0: 0.88, 3: 0.88, 8: 0.85, 7: 0.45}),
}


# ---- bonés da Quebrada Store (29/10): dad cap de 6 gomos (geometria do boné do gari aprovado)
def _bn(copa, aba=None, **kw):
    c = dict(GARI_CAMISA, bone=True, rugas=0.3, tecido='stretch_poplin',
             cores={0: copa, 10: copa, 13: aba or copa, 6: copa}, linha=copa, sem_pesponto=[6])
    c.update(kw); return c
BN = {
    1: _bn(lin('#1A1A1C'), estampas=[_est('N_coroa_branca.png', 0.0, 1.452, 0.040, 0.600, tags=(0,))]),
    2: _bn(lin('#D9DCD9'), lin('#F2F2EF'), estampas=[_est('N_coroa_verde.png', -0.038, 1.446, 0.024, 0.600, tags=(0,))]),
    3: _bn(lin('#3A3B3D'), borda_aba=dict(larg=0.0028, cor=lin('#9C9FA3')), estampas=[_est('N_coroa_branca.png', 0.034, 1.455, 0.034, 0.600, tags=(0,))]),
    4: _bn(lin('#ECE9E1'), cores={0: lin('#ECE9E1'), 10: lin('#ECE9E1'), 13: lin('#ECE9E1'), 6: lin('#ECE9E1')},
           artes=[(6, '../../Quebrada/logos/N4_patch.png', -0.034, 0.068, 1.432, 0.048)]),
    5: _bn(lin('#2D3A6B'), borda_aba=dict(larg=0.0030, cor=lin('#B81F2A')), estampas=[_est('N5_bordado.png', 0.0, 1.455, 0.078, 506 / 954, tags=(0,))]),
    6: _bn(lin('#7C7E80'), estampas=[_est('N6_empilhado.png', 0.0, 1.452, 0.036, 423 / 395, tags=(0,))]),
}


# ---- tênis e chinelos da Quebrada Store (29/10)
def _tn(base, painel, sola, cad, logo, logo_larg=0.075, **kw):
    c = dict(tecido='stretch_poplin', tile=0.05, var=0.20, forca_trama=0.35, rugas=0.15,
             cores={0: base, 1: sola, 2: kw.pop('forro', base), 3: kw.pop('lingua', base), 8: cad, 7: lin('#9A9C9E'),
                    4: kw.pop('calcanhar', painel)},
             rug={0: 0.45, 1: 0.70, 2: 0.80, 3: 0.75, 8: 0.85, 4: 0.45, 7: 0.35}, metal={7: 0.8}, linha=kw.pop('linha', base), pesponto=0.0, sem_pesponto=[0, 1, 2, 3, 4, 7, 8],
             tenis=dict(painel=painel, **kw.pop('tn', {})))
    if logo:
        c['estampas'] = [dict(arq=QL + logo, eixo='lado', caixa=(0.005, 0.005 + logo_larg, 0.052 - logo_larg * 0.3, 0.052 + logo_larg * 0.3), tags=(0,))]
    c.update(kw); return c
TN = {
    1: _tn(lin('#F1F1EE'), lin('#7E8183'), lin('#F3F1EA'), lin('#F1F1EE'), 'T_coroa_cinza.png', tn=dict(ilhoses=False, faixa_sola=lin('#2D5BC0')), forro=lin('#7E8183')),
    2: _tn(lin('#F2F2F0'), lin('#151515'), lin('#F2F2F0'), lin('#F2F2F0'), 'T_coroa_preta.png', forro=lin('#151515'), lingua=lin('#F2F2F0')),
    3: _tn(lin('#151515'), lin('#F0EEE6'), lin('#F0EEE6'), lin('#EDE6D6'), 'T3_placa.png', logo_larg=0.034, tn=dict(biqueira=False, ilhoses=False), forro=lin('#151515'), lingua=lin('#151515')),
    4: _tn(lin('#F2F2F0'), lin('#141414'), lin('#F2F2F0'), lin('#141414'), 'T_coroa_vermelha.png', tn=dict(faixa_sola=lin('#A8372B')), forro=lin('#141414'), lingua=lin('#141414')),
    5: dict(tecido='stretch_poplin', tile=0.05, var=0.10, forca_trama=0.15, rugas=0.05, cores={0: lin('#E8E4D4'), 1: lin('#E8E4D4')},
            rug={0: 0.55, 1: 0.60}, linha=lin('#E8E4D4'), pesponto=0.0, sem_pesponto=[0, 1],
            estampas=[dict(arq=QL + 'T_coroa_verde.png', eixo='topo', caixa=(-0.024, 0.024, 0.061, 0.090), tags=(0,), z_min=0.008, cx_pe=0.063)]),
    6: dict(tecido='stretch_poplin', tile=0.05, var=0.10, forca_trama=0.15, rugas=0.05, cores={0: lin('#171717'), 1: lin('#1C1C1C')},
            rug={0: 0.55, 1: 0.65}, linha=lin('#171717'), pesponto=0.0, sem_pesponto=[0, 1],
            estampas=[dict(arq=QL + 'T6_strap.png', eixo='topo', caixa=(-0.034, 0.034, 0.0686, 0.0814), tags=(0,), z_min=0.008, cx_pe=0.063)]),
}
