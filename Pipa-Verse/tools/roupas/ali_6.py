# 30/10/2026 — CONJUNTO 6 do AliExpress (corta-vento CROPPED em blocos + jogger com fita de letreiro + top cropped).
# Reaproveita o agasalho do conjunto 1 (ali_1): mesma jaqueta (molde "retro windbreaker", gola alta de pé, zíper, elástico
# franzido) cortada no alto da cintura, sem bolsos; blocos de cor no peito (bloco de cima + faixa), painel de contraste
# nas costas da manga raglan e FITA DE LETREIRO "REELO WEAR" (no lugar de SWIR/LOLANTA) do pé da gola até o punho;
# a calça é a jogger do conjunto 1 com a fita lateral; o top é uma regata cropped branca com elástico preto escrito.
# Tinta por atributos (distâncias), como no ali_1. Medidas em metros, frente = −Y.
import bpy, bmesh, numpy as np
from mathutils import Vector
import camisa, ali_1
from ali_1 import eh, _xyz, _faixa, attr, _lin
from camisa import eixo_braco, lacos_borda, corpo_bvh

ARTE = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/"
JAQ6 = dict(ali_1.JAQ, z_barra=0.885, barra=0.028, franzir=0.035, bolsos=False)
Y_PAINEL = 0.075           # linha das costas da manga (painel de contraste atrás dela)
FITA = 0.024               # largura da fita de letreiro
PER_FITA = 0.19            # comprimento de um "REELO WEAR" na fita (m)
Z_BLOCO, Z_FAIXA = 1.040, 0.995     # bloco de cima: da gola até Z_BLOCO; faixa: Z_FAIXA..Z_BLOCO

VAR6 = {
    'rosa':  dict(corpo='#F0399A', bloco='#E8F23A', faixa='#33B4F0', elastico='#E8F23A', fita='rosa'),
    'lilas': dict(corpo='#B9A0E8', bloco='#B4F23C', faixa='#202024', elastico='#B4F23C', fita='lilas'),
    'verde': dict(corpo='#4BE33A', bloco='#A98BE0', faixa='#202024', elastico='#A98BE0', fita='verde'),
    'azul':  dict(corpo='#2EA6E8', bloco='#F0479A', faixa='#A57BE0', elastico='#F0479A', fita='azul'),
}


def jaqueta(P=JAQ6):
    return ali_1.jaqueta(P)


def atributos_jaqueta(o):
    ali_1.atributos_jaqueta(o)
    P = np.array([v.co[:] for v in o.data.vertices]); ax_ = np.abs(P[:, 0])
    S, axv, L = eixo_braco(1)
    s = (np.c_[ax_, P[:, 1], P[:, 2]] - S) @ axv
    attr(o, 'a6_sup', P[:, 2] - (S[2] + axv[2] * s))           # acima (+) / abaixo do eixo do braço
    # painel das costas da manga: ângulo em volta do eixo do braço (não um plano Y: na barriga da manga o plano corria
    # rente à superfície e a borda saía em dentes); a1 'arco' = distância pelo contorno até a linha do painel (+ = costas)
    Pm = np.c_[ax_, P[:, 1], P[:, 2]]; rad = Pm - (S + np.outer(s, axv)); r = np.linalg.norm(rad, axis=1) + 1e-9
    nb = np.array([0.0, np.cos(np.radians(32)), -np.sin(np.radians(32))])
    attr(o, 'a6_arco', np.arcsin(np.clip(rad @ nb / r, -1, 1)) * r)


def _img(A, arq, u, v):
    cb = A.n('ShaderNodeCombineXYZ'); A.l(u, cb.inputs['X']); A.l(v, cb.inputs['Y'])
    ti = A.n('ShaderNodeTexImage', interpolation='Cubic', extension='REPEAT')
    ti.image = bpy.data.images.load(ARTE + arq, check_existing=True); A.l(cb.outputs[0], ti.inputs['Vector'])
    return ti.outputs['Color']


def regioes_jaqueta(V, P=JAQ6):
    L = _lin
    zt = P['z_barra'] + P['barra']; sp = P['manga_fim'] - P['punho']
    def raglan(A, at):                     # manga raglan (inclui a pala do ombro até o pé da gola): só a reta raglan
        return A.math('GREATER_THAN', at('a1_rag'), 0.0)
    def peito(A, at, tag):
        X = _xyz(A)
        return A.math('MULTIPLY', A.math('MULTIPLY', eh(A, tag, 0), A.math('SUBTRACT', 1.0, raglan(A, at))), A.math('LESS_THAN', X['Y'], 0.03))
    def elastico(A, at, tag):
        X = _xyz(A)
        barra = A.math('MULTIPLY', A.math('LESS_THAN', X['Z'], zt), A.math('GREATER_THAN', at('a1_r'), 0.12))
        punho = A.math('MULTIPLY', A.math('GREATER_THAN', at('a1_s'), sp), A.math('LESS_THAN', at('a1_r'), 0.12))
        return A.math('MULTIPLY', eh(A, tag, 0, 10, 11, 12), A.math('MAXIMUM', barra, punho))
    def costas_manga(A, at, tag):
        X = _xyz(A)
        return A.math('MULTIPLY', A.math('MULTIPLY', eh(A, tag, 0), raglan(A, at)), A.math('GREATER_THAN', at('a6_arco'), 0.0))
    def fita(A, at, tag):
        X = _xyz(A)
        dy = at('a6_arco')
        ok = A.math('MULTIPLY', A.math('MULTIPLY', eh(A, tag, 0), raglan(A, at)), A.math('LESS_THAN', A.math('ABSOLUTE', dy), FITA / 2))
        ok = A.math('MULTIPLY', ok, A.math('GREATER_THAN', at('a6_sup'), 0.0))
        return A.math('MULTIPLY', ok, A.math('LESS_THAN', at('a1_s'), sp))
    def cor_fita(A, at, tag):
        X = _xyz(A)
        u = A.math('DIVIDE', at('a1_s'), -PER_FITA)                      # sentido de leitura (não espelhado)
        v = A.math('ADD', A.math('DIVIDE', at('a6_arco'), FITA), 0.5)          # letreiro lido de fora (não espelhado)
        return _img(A, f"A6_fita_{V['fita']}.png", u, v)
    def bloco(z0, z1):
        return lambda A, at, tag: A.math('MULTIPLY', peito(A, at, tag), _faixa(A, _xyz(A)['Z'], z0, z1))
    return [(bloco(Z_BLOCO, 9.0), L(V['bloco'])), (bloco(Z_FAIXA, Z_BLOCO), L(V['faixa'])),
            (costas_manga, L(V['bloco'])), (elastico, L(V['elastico'])), (fita, cor_fita),
            (lambda A, at, tag: eh(A, tag, 1, 7), L(V['elastico'])), (lambda A, at, tag: eh(A, tag, 8), L('#C9CBCE'))]


def cfg_jaqueta(V):
    c = _lin(V['corpo'])
    return dict(tecido='terlenka', tile=0.10, var=0.18, forca_trama=0.30, rugas=0.9, rugas_escala=18.0,
                cores={0: c, 9: c, 10: c, 11: c, 12: c, 1: c, 7: c, 8: _lin('#C9CBCE')},
                rug={0: 0.36, 9: 0.36, 10: 0.36, 11: 0.48, 12: 0.48, 1: 0.6, 7: 0.45, 8: 0.30}, metal={8: 0.6},
                linha=c, pesponto=0.35, sem_pesponto=[1, 7, 8, 11, 12], mascara_g=[8])


# ---------------------------------------------------------------- calça: jogger do conjunto 1 + fita lateral de letreiro
def atributos_calca(o):
    ali_1.atributos_calca(o)
    P = np.array([v.co[:] for v in o.data.vertices])
    lado = np.where(P[:, 0] >= 0, 1.0, -1.0)
    dx = (P[:, 0] - lado * 0.061) * lado; dy = P[:, 1] - 0.030
    attr(o, 'a6_lado_s', -lado * np.arctan2(dy, dx) * np.hypot(dx, dy))   # sinal: letreiro nunca espelhado


def regioes_calca(V, P=ali_1.CALCA):
    zt = P['z_barra'] + P['punho']; w = 0.030
    def fita(A, at, tag):
        X = _xyz(A)
        return A.math('MULTIPLY', A.math('MULTIPLY', eh(A, tag, 0), A.math('LESS_THAN', A.math('ABSOLUTE', at('a6_lado_s')), w / 2)),
                      A.math('GREATER_THAN', X['Z'], zt))
    def cor_fita(A, at, tag):
        X = _xyz(A)
        return _img(A, f"A6_fita_{V['fita']}.png", A.math('DIVIDE', X['Z'], PER_FITA * w / FITA),
                    A.math('ADD', A.math('DIVIDE', at('a6_lado_s'), w), 0.5))
    return [(fita, cor_fita)]


def cfg_calca(V):
    c = _lin(V['corpo'])
    return dict(tecido='terlenka', tile=0.10, var=0.18, forca_trama=0.30, rugas=0.9, rugas_escala=18.0,
                cores={0: c, 3: c, 10: c, 11: c}, rug={0: 0.36, 3: 0.48, 11: 0.48}, linha=c, pesponto=0.35, sem_pesponto=[3, 11])


def assar(nome, var, tipo, uv=True):
    V = VAR6.get(var)
    if tipo == 'jaqueta': ali_1.fazer(nome, cfg_jaqueta(V), regioes_jaqueta(V), ali_1.franzidos_jaqueta(JAQ6))
    elif tipo == 'calca': ali_1.fazer(nome, cfg_calca(V), regioes_calca(V), ali_1.franzidos_calca(), uv=uv)
    else: ali_1.fazer(nome, cfg_top(), regioes_top(), [])


# ---------------------------------------------------------------- top cropped (regata branca, elástico preto escrito)
TOP = dict(z_barra=0.880, elastico=0.030, folga=0.0030, decote_frente=1.105, decote_costas=1.150, cava=0.115, alca=0.035)


def top(P=TOP):
    """Regata cropped justa sobre o molde "blue tank dress" do catálogo (decote e cavas prontos, alças largas): casca do
    molde suavizada (Catmull-Clark), cortada reta no alto da cintura, assentada na pele + folga; elástico de 3 cm (tag 3)
    na barra e bainhas dobradas para dentro no decote e nas cavas."""
    me = camisa.malha_suave('A6_Ref_tank_0_roupa', 1)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    bm.verts.ensure_lookup_table(); vis = set(); ilhas = []
    for v in bm.verts:                                   # só a maior ilha (o tecido de fora)
        if v in vis: continue
        pilha = [v]; il = []; vis.add(v)
        while pilha:
            a_ = pilha.pop(); il.append(a_)
            for e in a_.link_edges:
                b_ = e.other_vert(a_)
                if b_ not in vis: vis.add(b_); pilha.append(b_)
        ilhas.append(il)
    ilhas.sort(key=len)
    for il in ilhas[:-1]: bmesh.ops.delete(bm, geom=il, context='VERTS')
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, P['z_barra']), plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0008)
    corpo = corpo_bvh(); lt1 = camisa.bvh_de('LT1_guide')
    for _ in range(3):
        for v in bm.verts:                               # justo: pele + folga (nunca dentro da LT1)
            h = corpo.find_nearest(v.co)
            if h[0] is not None: v.co = h[0] + h[1] * P['folga']
        for _ in range(4):
            novos = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5)
                     for v in bm.verts if not v.is_boundary}
            for v, c in novos.items(): v.co = c
    for v in bm.verts:
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < P['folga']: v.co = h[0] + h[1] * P['folga']
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.normal_update()
    f0 = max(bm.faces, key=lambda f: f.calc_center_median().y * -1)  # face mais à frente: normal tem que apontar para -Y
    if f0.normal.y > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:]); bm.normal_update()
    lay = bm.faces.layers.int.new('peca')
    for l in lacos_borda(bm):
        for _ in range(6):
            cs = [v.co.copy() for v in l]; n = len(l)
            for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
        if sum(v.co.z for v in l) / len(l) < 0.95:
            for v in l: v.co.z = P['z_barra']
            camisa.barra_horizontal(bm, l, esp=0.0025, fundo=0.015, tag=3)
        # decote e cavas: borda limpa do molde, sem dobra (a dobra a 3 mm da pele brigava com ela e serrilhava)
    for f in bm.faces:
        if f[lay] == 0 and f.calc_center_median().z < P['z_barra'] + P['elastico']: f[lay] = 3
    return bm


def regioes_top(P=TOP):
    def faixa(A, at, tag):
        return A.math('MULTIPLY', eh(A, tag, 0, 3), A.math('LESS_THAN', _xyz(A)['Z'], P['z_barra'] + P['elastico']))
    def cor(A, at, tag):
        X = _xyz(A)
        ang = A.math('ARCTAN2', A.math('SUBTRACT', X['Y'], 0.03), X['X'])
        u = A.math('MULTIPLY', ang, 5.0 / (2 * np.pi))                  # 5 "REELO WEAR" na volta (emenda sem salto)
        v = A.math('DIVIDE', A.math('SUBTRACT', X['Z'], P['z_barra']), P['elastico'])
        return _img(A, 'A6_faixa_top.png', u, v)
    return [(faixa, cor)]


def cfg_top():
    b = _lin('#F2F2EF')
    return dict(tecido='cotton_jersey', tile=0.05, var=0.25, forca_trama=0.5, rugas=0.3,
                cores={0: b, 3: b, 10: b}, rug={0: 0.80, 3: 0.70}, linha=b, pesponto=0.5, sem_pesponto=[3])
