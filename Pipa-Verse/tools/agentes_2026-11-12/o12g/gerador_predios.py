# O12G — gerador paramétrico de prédios low poly com cara de centro de cidade brasileira.
# Roda dentro do Blender aberto (MCP). Cada prédio sai com a pegada (largura X × fundo Y) e a altura total exatas
# do prédio que substitui. Frente = -Y do Blender. Origem = centro da pegada no chão (z = 0).
# Materiais compartilhados (texturas de texturas_predios.py); a cor do reboco/pastilha vem da paleta.
import bpy, bmesh, math, random
from mathutils import Vector

ATLAS_CEL = {  # índice da célula no atlas 4x4
    'correr_cortina': 0, 'correr_escuro': 1, 'correr_persiana': 2, 'correr_reflexo': 3, 'correr_grade': 4,
    'basculante': 5, 'veneziana_meia': 6, 'veneziana': 7, 'pjanela': 8, 'pjanela_cortina': 9,
    'vitrine': 10, 'aco': 11, 'aco_verde': 12, 'entrada': 13, 'fita': 14, 'letreiro': 15, 'ar': 15,
}
JANELAS_RES = ['correr_cortina', 'correr_escuro', 'correr_persiana', 'correr_reflexo', 'veneziana_meia', 'veneziana']

PALETA_REBOCO = {  # cores comuns de prédio de centro brasileiro
    'branco': (0.93, 0.92, 0.88), 'creme': (0.95, 0.88, 0.72), 'amarelo': (0.96, 0.82, 0.48),
    'salmao': (0.93, 0.70, 0.58), 'terracota': (0.78, 0.45, 0.33), 'verde_agua': (0.66, 0.84, 0.78),
    'azul_claro': (0.68, 0.79, 0.88), 'cinza': (0.72, 0.72, 0.70), 'rosa': (0.92, 0.74, 0.74), 'ocre': (0.84, 0.66, 0.40),
}
PALETA_PASTILHA = {
    'past_branca': (0.92, 0.92, 0.90), 'past_azul': (0.45, 0.58, 0.72), 'past_verde': (0.50, 0.66, 0.58),
    'past_bege': (0.82, 0.74, 0.62), 'past_marrom': (0.52, 0.38, 0.30), 'past_cinza': (0.60, 0.62, 0.64),
}


# ----------------------------------------------------------------------------------------------------------------
# Materiais compartilhados
# ----------------------------------------------------------------------------------------------------------------
def _img(n):
    return bpy.data.images[n]


def _mat_tex(nome, cor_img, nrm_img, tinta=(1, 1, 1), rug=0.85, forca_n=0.6, mascara=None, alfa=False):
    m = bpy.data.materials.get(nome)
    if m:
        return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree
    b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = rug
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = _img(cor_img)
    if tinta != (1, 1, 1):
        mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'
        mx.inputs['Factor'].default_value = 1.0
        mx.inputs[7].default_value = (*tinta, 1)
        nt.links.new(t.outputs['Color'], mx.inputs[6]); nt.links.new(mx.outputs[2], b.inputs['Base Color'])
    else:
        nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
    if alfa:
        nt.links.new(t.outputs['Alpha'], b.inputs['Alpha']); m.surface_render_method = 'DITHERED'
        m.use_backface_culling = False
    if nrm_img:
        tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = _img(nrm_img)
        nm = nt.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = forca_n
        nt.links.new(tn.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], b.inputs['Normal'])
    if mascara:
        tm = nt.nodes.new('ShaderNodeTexImage'); tm.image = _img(mascara)
        sp = nt.nodes.new('ShaderNodeSeparateColor')
        nt.links.new(tm.outputs['Color'], sp.inputs['Color'])
        nt.links.new(sp.outputs['Red'], b.inputs['Metallic']); nt.links.new(sp.outputs['Green'], b.inputs['Roughness'])
    return m


def _mat_cor(nome, cor, rug=0.5, metal=0.0):
    m = bpy.data.materials.get(nome)
    if m:
        return m
    m = bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*cor, 1); b.inputs['Roughness'].default_value = rug
    b.inputs['Metallic'].default_value = metal
    return m


def materiais(cor_reboco, cor_pastilha):
    return {
        'reboco': _mat_tex('LP_Reboco_' + cor_reboco, 'LP_reboco_cor', 'LP_reboco_normal', PALETA_REBOCO[cor_reboco], 0.9, 0.5),
        'pastilha': _mat_tex('LP_Pastilha_' + cor_pastilha, 'LP_pastilha_cor', 'LP_pastilha_normal', PALETA_PASTILHA[cor_pastilha], 0.45, 0.8),
        'concreto': _mat_tex('LP_Concreto', 'LP_concreto_cor', 'LP_concreto_normal', (1, 1, 1), 0.92, 0.6),
        'atlas': _mat_tex('LP_Fachada_Atlas', 'LP_fachada_atlas_cor', 'LP_fachada_atlas_normal', (1, 1, 1), 0.3, 1.0, mascara='LP_fachada_atlas_mascara'),
        'guarda': _mat_tex('LP_GuardaCorpo', 'LP_guardacorpo_cor', None, (1, 1, 1), 0.35, alfa=True),
        'caixa': _mat_cor('LP_CaixaDagua_Azul', (0.10, 0.32, 0.62), 0.45),
        'telha': _mat_tex('LP_Telha_Fibrocimento', 'LP_telha_cor', 'LP_telha_normal', (1, 1, 1), 0.85, 0.8),
        'escuro': _mat_cor('LP_Vao_Escuro', (0.035, 0.035, 0.04), 0.9),
    }


ESCALA_UV = {'reboco': 4.0, 'pastilha': 1.0, 'concreto': 3.0, 'telha': 3.0, 'escuro': 1.0, 'caixa': 1.0, 'guarda': 2.0}


# ----------------------------------------------------------------------------------------------------------------
# Construtor de malha
# ----------------------------------------------------------------------------------------------------------------
class Malha:
    def __init__(s, mats):
        s.mats = mats; s.ordem = list(mats.keys())
        s.v = []; s.f = []; s.uv = []; s.mi = []
        s.lod = 0  # 1 = versão de longe (fachada inteira, janelas chapadas)

    def face(s, pts, mat, uv=None):
        pts = [Vector(p) for p in pts]
        if uv is None:
            n = (pts[1] - pts[0]).cross(pts[2] - pts[0]); k = ESCALA_UV.get(mat, 3.0)
            ax = max(range(3), key=lambda i: abs(n[i]))
            if ax == 2:
                uv = [(p.x / k, p.y / k) for p in pts]
            elif ax == 0:
                uv = [(p.y / k * (1 if n.x > 0 else -1), p.z / k) for p in pts]
            else:
                uv = [(p.x / k * (-1 if n.y > 0 else 1), p.z / k) for p in pts]
        b = len(s.v); s.v += [tuple(p) for p in pts]
        s.f.append(tuple(range(b, b + len(pts)))); s.uv.append(uv); s.mi.append(s.ordem.index(mat))

    def caixa(s, lo, hi, mat, sem=(), mats_face=None):
        """Caixa alinhada; 'sem' = faces omitidas ('-z','+z','-x','+x','-y','+y')."""
        x0, y0, z0 = lo; x1, y1, z1 = hi
        F = {
            '-z': [(x0, y0, z0), (x0, y1, z0), (x1, y1, z0), (x1, y0, z0)],
            '+z': [(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)],
            '-y': [(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)],
            '+y': [(x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1)],
            '-x': [(x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1)],
            '+x': [(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)],
        }
        for k, p in F.items():
            if k in sem:
                continue
            mm = (mats_face or {}).get(k, mat)
            if isinstance(mm, tuple):  # ('atlas', celula)
                s.face(p, 'atlas', uv_cel(mm[1]))
            else:
                s.face(p, mm)

    def cilindro(s, c, r, z0, z1, mat, lados=10, tampa=True):
        pts = [(c[0] + r * math.cos(2 * math.pi * i / lados), c[1] + r * math.sin(2 * math.pi * i / lados)) for i in range(lados)]
        for i in range(lados):
            a, b = pts[i], pts[(i + 1) % lados]
            s.face([(a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1)], mat,
                   [(i / lados * 3, 0), ((i + 1) / lados * 3, 0), ((i + 1) / lados * 3, 1), (i / lados * 3, 1)])
        if tampa:
            s.face([(p[0], p[1], z1) for p in pts], mat)

    def objeto(s, nome, col):
        me = bpy.data.meshes.new(nome)
        me.from_pydata(s.v, [], s.f)
        uvl = me.uv_layers.new(name='UVMap')
        li = 0
        for fi, poly in enumerate(me.polygons):
            for k, l in enumerate(poly.loop_indices):
                uvl.data[l].uv = s.uv[fi][k]
        for k in s.ordem:
            me.materials.append(s.mats[k])
        me.polygons.foreach_set('material_index', s.mi)
        me.validate(clean_customdata=False)
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
        bm.to_mesh(me); bm.free()
        me.update()
        # remove materiais sem uso
        usados = sorted(set(p.material_index for p in me.polygons))
        ob = bpy.data.objects.new(nome, me); col.objects.link(ob)
        for p in me.polygons:
            p.use_smooth = False
        return ob


def uv_cel(i, folga=2 / 1024):
    r, c = divmod(i, 4)
    u0, u1 = c / 4 + folga, (c + 1) / 4 - folga
    v1, v0 = 1 - r / 4 - folga, 1 - (r + 1) / 4 + folga  # linha 0 do atlas = topo da imagem
    if i == 15:  # metade de cima = letreiro (o ar-condicionado usa uv_ar)
        v0 = 1 - r / 4 - 1 / 8 + folga
    return [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]


def uv_ar(folga=2 / 1024):
    r, c = 3, 3
    return [(c / 4 + 0.01, 1 - (r + 1) / 4 + folga), ((c + 1) / 4 - 0.01, 1 - (r + 1) / 4 + folga),
            ((c + 1) / 4 - 0.01, 1 - r / 4 - 1 / 8 - folga), (c / 4 + 0.01, 1 - r / 4 - 1 / 8 - folga)]


# ----------------------------------------------------------------------------------------------------------------
# Fachada
# ----------------------------------------------------------------------------------------------------------------
class Fachada:
    """Plano de uma fachada: origem o (canto esquerdo, vendo de fora), direção u ao longo, normal n para fora."""

    def __init__(s, o, u, n, L):
        s.o = Vector(o); s.u = Vector(u); s.n = Vector(n); s.L = L

    def p(s, a, z, d=0.0):
        return tuple(s.o + s.u * a + s.n * d + Vector((0, 0, z)))

    def quad(s, M, a0, a1, z0, z1, mat, d=0.0, uv=None, lod1=False):
        if a1 - a0 < 1e-4 or z1 - z0 < 1e-4 or (M.lod and not lod1):
            return
        M.face([s.p(a0, z0, d), s.p(a1, z0, d), s.p(a1, z1, d), s.p(a0, z1, d)], mat, uv)

    def vao(s, M, a0, a1, z0, z1, cel, prof=0.12, mat_borda='reboco', peitoril=True, mat_vao=None):
        """Abertura rebaixada: 4 faces de requadro + vidro/porta no fundo (célula do atlas) + peitoril saliente."""
        P = lambda a, z, d: s.p(a, z, d)
        if M.lod:  # longe: só o vidro/porta chapado 15 cm à frente da parede (19/11 T18: com 1 cm piscava de longe — z-fighting)
            q = [P(a0, z0, 0.15), P(a1, z0, 0.15), P(a1, z1, 0.15), P(a0, z1, 0.15)]
            M.face(q, mat_vao) if mat_vao else M.face(q, 'atlas', uv_cel(ATLAS_CEL[cel]))
            return
        M.face([P(a0, z0, 0), P(a0, z0, -prof), P(a0, z1, -prof), P(a0, z1, 0)], mat_borda)  # lateral esq
        M.face([P(a1, z0, -prof), P(a1, z0, 0), P(a1, z1, 0), P(a1, z1, -prof)], mat_borda)  # lateral dir
        M.face([P(a0, z1, 0), P(a0, z1, -prof), P(a1, z1, -prof), P(a1, z1, 0)], mat_borda)  # verga
        M.face([P(a0, z0, -prof), P(a0, z0, 0), P(a1, z0, 0), P(a1, z0, -prof)], mat_borda)  # fundo do peitoril
        if mat_vao:
            M.face([P(a0, z0, -prof), P(a1, z0, -prof), P(a1, z1, -prof), P(a0, z1, -prof)], mat_vao)
        else:
            M.face([P(a0, z0, -prof), P(a1, z0, -prof), P(a1, z1, -prof), P(a0, z1, -prof)], 'atlas', uv_cel(ATLAS_CEL[cel]))
        if peitoril:  # pingadeira de granito/concreto 4 cm saliente
            e, h = 0.05, 0.04
            b0, b1 = a0 - 0.06, a1 + 0.06
            M.face([P(b0, z0 - h, e), P(b1, z0 - h, e), P(b1, z0, e), P(b0, z0, e)], 'concreto')
            M.face([P(b0, z0, e), P(b1, z0, e), P(b1, z0, 0), P(b0, z0, 0)], 'concreto')
            M.face([P(b0, z0 - h, 0), P(b1, z0 - h, 0), P(b1, z0 - h, e), P(b0, z0 - h, e)], 'concreto')
            M.face([P(b0, z0 - h, 0), P(b0, z0 - h, e), P(b0, z0, e), P(b0, z0, 0)], 'concreto')
            M.face([P(b1, z0 - h, e), P(b1, z0 - h, 0), P(b1, z0, 0), P(b1, z0, e)], 'concreto')

    def caixa_saliente(s, M, a0, a1, z0, z1, d0, d1, mat, frente=None):
        """Caixa colada na fachada (d0..d1 para fora): marquise, sacada, ar-condicionado, letreiro."""
        if M.lod and (d1 - d0 < 0.5 or z1 - z0 > 0.3):  # longe: só lajes de marquise/sacada
            return
        P = lambda a, z, d: s.p(a, z, d)
        fr = [P(a0, z0, d1), P(a1, z0, d1), P(a1, z1, d1), P(a0, z1, d1)]
        if frente == 'ar':
            M.face(fr, 'atlas', uv_ar())
        elif frente is not None:
            M.face(fr, 'atlas', uv_cel(ATLAS_CEL[frente]))
        else:
            M.face(fr, mat)
        M.face([P(a0, z1, d1), P(a1, z1, d1), P(a1, z1, d0), P(a0, z1, d0)], mat)  # topo
        M.face([P(a0, z0, d0), P(a1, z0, d0), P(a1, z0, d1), P(a0, z0, d1)], mat)  # fundo
        M.face([P(a0, z0, d0), P(a0, z0, d1), P(a0, z1, d1), P(a0, z1, d0)], mat)
        M.face([P(a1, z0, d1), P(a1, z0, d0), P(a1, z1, d0), P(a1, z1, d1)], mat)


def ritmo(L, modulo, margem):
    """Posições (a0,a1) dos vãos ao longo de L, centralizados, com 'modulo' de eixo a eixo."""
    k = max(1, int((L - 2 * margem) // modulo))
    usado = k * modulo
    ini = (L - usado) / 2
    return [ini + i * modulo for i in range(k)], modulo


# ----------------------------------------------------------------------------------------------------------------
# Prédio
# ----------------------------------------------------------------------------------------------------------------
def predio(nome, W, D, H, tipo, cor='creme', past='past_branca', semente=1, col=None, local=(0, 0, 0), empenas_cegas=False, lod=0):
    rnd = random.Random(semente)
    M = Malha(materiais(cor, past)); M.lod = lod
    comercial = tipo in ('A', 'C', 'F', 'H', 'I')
    # Tudo (marquise, sacada, ar-condicionado) cabe DENTRO da pegada W x D: o corpo recua o quanto cada lado projeta.
    sac_f = 1.25 if tipo in ('D', 'G') else (1.1 if tipo in ('C', 'E', 'J') else 0.0)
    ins_f = max(1.0 if tipo == 'A' else 1.4, sac_f) if comercial else max(1.2, sac_f)
    ins_b = 0.08 if tipo in ('F', 'H') else (0.38 if tipo == 'J' else max(0.38, sac_f))   # F/H: fita de vidro, sem ar-condicionado; só o friso
    ins_d = 1.4 if tipo in ('C', 'F', 'H') else 0.38
    ins_e = 1.4 if tipo in ('F', 'H') else 0.38
    x0, x1, y0, y1 = -W / 2 + ins_e, W / 2 - ins_d, -D / 2 + ins_f, D / 2 - ins_b
    W, D = x1 - x0, y1 - y0
    # alturas: térreo, andares, platibanda, coroamento (casa de máquinas/caixa d'água)
    ht = {'A': 3.6, 'B': 3.0, 'C': 4.2, 'D': 3.4, 'E': 3.6, 'F': 4.5, 'G': 4.0, 'H': 5.0, 'I': 4.2, 'J': 3.0}[tipo]
    plat = 1.0 if tipo not in ('I',) else 0.8
    coroa = 0.0
    if tipo in ('C', 'D', 'E', 'F', 'G', 'H', 'J'):
        coroa = 3.2
    elif tipo in ('B',):
        coroa = 1.9
    elif tipo == 'A':
        coroa = 1.6 if H > 9 else 0.0
    Hc = H - coroa - plat                     # topo da laje de cobertura
    livre = Hc - ht
    n = max(0, int(livre / 2.85 + 1e-6))
    pe = min(3.1, livre / n) if n else 0.0    # pé-direito dos andares (2,85–3,10 m)
    sobra = livre - n * pe                     # vai para o térreo (até +1,4 m) e o resto para a platibanda
    ht += min(sobra, 1.4); plat += sobra - min(sobra, 1.4)
    if n == 0:
        ht = Hc
    zt = [0.0] + [ht + i * pe for i in range(n + 1)]   # z de cada piso; zt[-1] = laje de cobertura

    fach = {
        'frente': Fachada((x0, y0, 0), (1, 0, 0), (0, -1, 0), W),
        'dir': Fachada((x1, y0, 0), (0, 1, 0), (1, 0, 0), D),
        'fundo': Fachada((x1, y1, 0), (-1, 0, 0), (0, 1, 0), W),
        'esq': Fachada((x0, y1, 0), (0, -1, 0), (-1, 0, 0), D),
    }
    # ritmo de janelas por tipo
    mod = {'A': 3.2, 'B': 3.0, 'C': 3.2, 'D': 3.4, 'E': 3.3, 'F': 2.4, 'G': 4.2, 'H': 2.6, 'I': 4.5, 'J': 4.2}[tipo]
    jl = {'A': 1.5, 'B': 1.5, 'C': 1.6, 'D': 1.8, 'E': 1.6, 'F': 2.0, 'G': 2.2, 'H': 2.3, 'I': 3.6, 'J': 2.0}[tipo]
    sacada = tipo in ('C', 'D', 'E', 'G', 'J')
    corrida = tipo in ('D', 'G')
    faixa_past = tipo in ('C', 'D', 'E', 'G')  # pilares/peitoris de pastilha
    fita = tipo in ('F', 'H')
    var_jan = rnd.sample(JANELAS_RES, 4)

    for lado, F in fach.items():
        L = F.L
        cegas = empenas_cegas and lado in ('esq', 'dir')  # empena cega só quando o prédio é colado no vizinho
        pos, m = ritmo(L, mod, 0.6)
        # ---------------- térreo ----------------
        if comercial and lado == 'frente' or (tipo == 'C' and lado in ('frente', 'dir')) or (tipo in ('F', 'H') and lado != 'fundo'):
            # lojas: vãos de 3,6–5 m com porta de aço / vitrine, pilares, marquise e letreiro
            bays, mb = ritmo(L, 4.4 if tipo != 'I' else 4.0, 0.4)
            a_prev = 0.0
            for i, a in enumerate(bays):
                b0, b1 = a + 0.35, a + mb - 0.35
                F.quad(M, a_prev, b0, 0, ht, 'pastilha' if faixa_past or rnd.random() < 0.4 else 'reboco')
                cel = rnd.choice(['aco', 'aco', 'vitrine', 'aco_verde', 'vitrine'])
                if lado == 'frente' and i == len(bays) // 2 and tipo not in ('A', 'I'):
                    cel = 'entrada'
                F.vao(M, b0, b1, 0.0, min(ht - 0.9, 3.0), cel, 0.25, 'concreto', peitoril=False)
                F.quad(M, b0, b1, min(ht - 0.9, 3.0), ht, 'reboco')
                a_prev = b1
            F.quad(M, a_prev, L, 0, ht, 'reboco')
            # marquise contínua de concreto e letreiros
            F.caixa_saliente(M, 0.0, L, ht - 0.75, ht - 0.55, 0.0, 1.4 if tipo != 'A' else 1.0, 'concreto')
            for a in bays:
                if rnd.random() < 0.8:
                    F.caixa_saliente(M, a + 0.5, a + mb - 0.5, ht - 0.55, ht - 0.05, 0.0, 0.12, 'concreto', frente='letreiro')
        elif cegas:
            F.quad(M, 0, L, 0, ht, 'reboco')
        else:
            # térreo residencial: porta do prédio (frente) e janelas com grade
            a_prev = 0.0
            for i, a in enumerate(pos):
                c = a + m / 2
                if lado == 'frente' and i == len(pos) // 2:
                    b0, b1 = c - 0.9, c + 0.9; z0, z1 = 0.0, 2.4; cel = 'entrada'
                else:
                    b0, b1 = c - jl / 2, c + jl / 2; z0, z1 = 1.1, 2.3; cel = 'correr_grade'
                F.quad(M, a_prev, b0, 0, ht, 'reboco')
                F.quad(M, b0, b1, 0, z0, 'pastilha' if faixa_past else 'reboco')
                F.vao(M, b0, b1, z0, z1, cel, 0.12, 'reboco', peitoril=(z0 > 0))
                F.quad(M, b0, b1, z1, ht, 'reboco')
                a_prev = b1
            F.quad(M, a_prev, L, 0, ht, 'reboco')
            if lado == 'frente':  # marquise da entrada
                c = pos[len(pos) // 2] + m / 2
                F.caixa_saliente(M, c - 1.6, c + 1.6, 2.6, 2.8, 0.0, 1.2, 'concreto')

        # ---------------- andares ----------------
        for k in range(1, n + 1):
            za, zb = zt[k], zt[k + 1]
            if cegas:
                F.quad(M, 0, L, za, zb, 'reboco')
                continue
            if fita:
                # janela em fita: peitoril de pastilha + vidro contínuo entre pilares de borda
                zj0, zj1 = za + 0.95, zb - 0.35
                F.quad(M, 0, L, za, zj0, 'pastilha')
                F.quad(M, 0, 0.6, zj0, zj1, 'pastilha'); F.quad(M, L - 0.6, L, zj0, zj1, 'pastilha')
                segs = max(1, int((L - 1.2) // 6.0))
                sl = (L - 1.2) / segs
                for sgi in range(segs):
                    F.vao(M, 0.6 + sgi * sl, 0.6 + (sgi + 1) * sl, zj0, zj1, 'fita', 0.10, 'concreto', peitoril=False)
                    # ar-condicionado de janela no peitoril (escritório brasileiro), fora da fachada dos fundos
                    if lado != 'fundo' and rnd.random() < 0.3:
                        ax = 0.6 + sgi * sl + rnd.uniform(0.4, max(0.5, sl - 1.2))
                        F.caixa_saliente(M, ax, ax + 0.7, zj0 - 0.55, zj0 - 0.1, 0.0, 0.38, 'concreto', frente='ar')
                F.quad(M, 0, L, zj1, zb, 'concreto')
                continue
            jan_andar = var_jan[k % len(var_jan)]
            a_prev = 0.0
            for i, a in enumerate(pos):
                c = a + m / 2
                eh_sacada = sacada and (lado == 'frente' or (lado == 'fundo' and tipo != 'J')) and (corrida or (i % 2 == (k % 2)))  # J (lâmina): sacadas só na frente
                banheiro = (lado in ('esq', 'dir') and i % 3 == 1)
                if eh_sacada:
                    b0, b1 = c - 0.95, c + 0.95; z0, z1 = za + 0.05, za + 2.25
                    cel = rnd.choice(['pjanela', 'pjanela_cortina'])
                elif banheiro:
                    b0, b1 = c - 0.35, c + 0.35; z0, z1 = za + 1.6, za + 2.2; cel = 'basculante'
                else:
                    b0, b1 = c - jl / 2, c + jl / 2; z0, z1 = za + 1.0, za + 2.2
                    cel = jan_andar if rnd.random() < 0.7 else rnd.choice(JANELAS_RES)
                mat_pilar = 'pastilha' if faixa_past and (i % 2 == 0) else 'reboco'
                F.quad(M, a_prev, b0, za, zb, mat_pilar if a_prev > 0 else 'reboco')
                F.quad(M, b0, b1, za, z0, 'pastilha' if faixa_past else 'reboco')
                F.vao(M, b0, b1, z0, z1, cel, 0.12, 'reboco', peitoril=not eh_sacada)
                F.quad(M, b0, b1, z1, zb, 'reboco')
                a_prev = b1
                # ar-condicionado (caixa saliente) em parte das janelas
                if not eh_sacada and not banheiro and rnd.random() < 0.22:
                    F.caixa_saliente(M, b1 + 0.15, b1 + 0.85, z0 + 0.05, z0 + 0.50, 0.0, 0.38, 'concreto', frente='ar')
                # sacada individual
                if eh_sacada and not corrida:
                    s0, s1 = b0 - 0.4, b1 + 0.4
                    F.caixa_saliente(M, s0, s1, za - 0.12, za + 0.02, 0.0, 1.1, 'concreto')
                    _guarda(M, F, s0, s1, za + 0.02, 1.1, 1.1)
            F.quad(M, a_prev, L, za, zb, 'reboco')
            if corrida and lado in ('frente', 'fundo'):
                F.caixa_saliente(M, 0.3, L - 0.3, za - 0.14, za + 0.02, 0.0, 1.25, 'concreto')
                _guarda(M, F, 0.3, L - 0.3, za + 0.02, 1.25, 1.1)
        # platibanda (prolonga a fachada) + friso
        F.quad(M, 0, L, zt[-1], zt[-1] + plat, 'reboco')
        if M.lod:  # longe: a fachada inteira numa face só (térreo + andares + platibanda)
            F.quad(M, 0, L, 0, zt[-1] + plat, 'reboco', lod1=True)
        F.caixa_saliente(M, 0.0, L, zt[-1] - 0.25, zt[-1], 0.0, 0.08, 'pastilha' if faixa_past else 'concreto')

    # ---------------- cobertura ----------------
    zc = zt[-1]; e = 0.15
    M.face([(x0 + e, y0 + e, zc), (x1 - e, y0 + e, zc), (x1 - e, y1 - e, zc), (x0 + e, y1 - e, zc)], 'concreto' if tipo != 'I' else 'telha')
    # topo e face interna da platibanda
    zp = zc + plat
    M.face([(x0, y0, zp), (x1, y0, zp), (x1 - e, y0 + e, zp), (x0 + e, y0 + e, zp)], 'concreto')
    M.face([(x1, y0, zp), (x1, y1, zp), (x1 - e, y1 - e, zp), (x1 - e, y0 + e, zp)], 'concreto')
    M.face([(x1, y1, zp), (x0, y1, zp), (x0 + e, y1 - e, zp), (x1 - e, y1 - e, zp)], 'concreto')
    M.face([(x0, y1, zp), (x0, y0, zp), (x0 + e, y0 + e, zp), (x0 + e, y1 - e, zp)], 'concreto')
    for a, b in (((x0 + e, y0 + e), (x1 - e, y0 + e)), ((x1 - e, y0 + e), (x1 - e, y1 - e)), ((x1 - e, y1 - e), (x0 + e, y1 - e)), ((x0 + e, y1 - e), (x0 + e, y0 + e))):
        M.face([(b[0], b[1], zc), (a[0], a[1], zc), (a[0], a[1], zp), (b[0], b[1], zp)], 'reboco')
    # casa de máquinas + reservatório (prédios com elevador) ou caixa d'água de fibra (pequenos)
    if coroa >= 3.0:
        cw, cd = min(6.0, W * 0.4), min(5.0, D * 0.4)
        cx, cy = (x0 + x1) / 2 + rnd.uniform(-W * 0.12, W * 0.12), (y0 + y1) / 2 + rnd.uniform(-D * 0.1, D * 0.1)
        M.caixa((cx - cw / 2, cy - cd / 2, zc), (cx + cw / 2, cy + cd / 2, zc + plat + coroa - 0.1), 'reboco', sem=('-z',))
        M.caixa((cx - cw / 2 - 0.15, cy - cd / 2 - 0.15, zc + plat + coroa - 0.1), (cx + cw / 2 + 0.15, cy + cd / 2 + 0.15, H), 'concreto', sem=('-z',))
        # porta de acesso da cobertura (19/11 T18: 6 cm na frente da casa de máquinas; com 1 cm piscava)
        M.face([(cx - 0.45, cy - cd / 2 - 0.06, zc), (cx + 0.45, cy - cd / 2 - 0.06, zc), (cx + 0.45, cy - cd / 2 - 0.06, zc + 2.1), (cx - 0.45, cy - cd / 2 - 0.06, zc + 2.1)], 'atlas', uv_cel(ATLAS_CEL['aco']))
    elif coroa > 0:
        nc = 1 if W * D < 250 else 2
        for j in range(nc):
            cx = (x0 + x1) / 2 + (j - (nc - 1) / 2) * 2.6 + rnd.uniform(-0.5, 0.5); cy = (y0 + y1) / 2 + rnd.uniform(-D * 0.2, D * 0.2)
            M.caixa((cx - 0.9, cy - 0.9, zc), (cx + 0.9, cy + 0.9, zc + 0.5), 'concreto', sem=('-z',))  # base
            M.cilindro((cx, cy), 0.75, zc + 0.5, H - 0.12, 'caixa', 10)
            M.cilindro((cx, cy), 0.80, H - 0.12, H, 'caixa', 10)

    ob = M.objeto(nome, col or bpy.context.scene.collection)
    ob.location = Vector(local)
    xs = [v.co.x for v in ob.data.vertices]; ys = [v.co.y for v in ob.data.vertices]; zs = [v.co.z for v in ob.data.vertices]
    ob['o12g_tipo'] = tipo
    ob['o12g_corpo'] = [x0, x1, y0, y1, 0.0, zt[-1] + plat]  # caixa do corpo (para o colisor), sem marquise/sacada
    ob['o12g_caixa'] = f'{max(xs) - min(xs):.2f} x {max(ys) - min(ys):.2f} x {max(zs) - min(zs):.2f} (min z {min(zs):.2f})'
    return ob


def _guarda(M, F, a0, a1, z, prof, alt):
    """Guarda-corpo de alumínio (plano com alfa) na frente e nas laterais da sacada."""
    if M.lod:
        return
    k = ESCALA_UV['guarda']
    P = lambda a, zz, d: F.p(a, zz, d)
    L = a1 - a0
    M.face([P(a0, z, prof), P(a1, z, prof), P(a1, z + alt, prof), P(a0, z + alt, prof)], 'guarda', [(0, 0), (L / k, 0), (L / k, 1), (0, 1)])
    M.face([P(a0, z, 0), P(a0, z, prof), P(a0, z + alt, prof), P(a0, z + alt, 0)], 'guarda', [(0, 0), (prof / k, 0), (prof / k, 1), (0, 1)])
    M.face([P(a1, z, prof), P(a1, z, 0), P(a1, z + alt, 0), P(a1, z + alt, prof)], 'guarda', [(0, 0), (prof / k, 0), (prof / k, 1), (0, 1)])


def tri(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)
