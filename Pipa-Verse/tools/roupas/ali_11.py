# 30/10/2026 — CONJUNTO 11 do AliExpress: moletom careca infantil com "LOVE LOVE" preto contornando a gola, laço xadrez
# (vichy preto e branco) no meio da frente e barra de camisa xadrez saindo por baixo (falsa sobreposição, cantos
# arredondados nas laterais) + calça jeans azul-marinho de cós de elástico na cor do moletom, forro xadrez aparecendo na boca
# dos bolsos da frente e barra virada xadrez. Moletom = moletom.montar (careca aprovado) sobre o molde do suéter do
# catálogo; calça = calca.base + virilha lisa (jogo infantil). Xadrez procedural no shader (sem textura de terceiros).
import bpy, bmesh, numpy as np
from mathutils import Vector
import camisa, moletom, calca, jeans, shorts, ali_1
import detalhes as dt
from ali_1 import eh, _xyz, _faixa, _lin
from camisa import lacos_borda, corpo_bvh
from calca import PERNA

ARTE = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/"
MOL = dict(moletom.CARECA, ref='A1_Ref_sweater_0_roupa', z_barra=0.700)
VAR11 = {'rosa': '#F4B8C8', 'verde': '#7FE3D2', 'amarelo': '#F2E33A'}
XADREZ = 0.0085            # passo do vichy (m)
T_XADREZ = 13; T_LACO = 14


# ---------------------------------------------------------------- moletom
def moletom11(P=MOL):
    bm = moletom.montar(P)
    ali_1.por_fora_lb1(bm, 0.006, z1=0.76, z2=0.80)
    barra_xadrez(bm, P)
    laco(bm, P)
    return bm


def barra_xadrez(bm, P, desce=0.045, sobe=0.025, tag=T_XADREZ, n=160):
    """Barra da 'camisa' xadrez saindo por baixo do moletom: anel entre a pele e a ribana (por fora da LB1), da altura
    'sobe' acima da barra até 'desce' abaixo; borda de baixo com cantos arredondados nas laterais (fenda da fralda) e
    bainha dobrada para dentro."""
    lay = bm.faces.layers.int.get('peca')
    corpo = corpo_bvh(); lb1 = camisa.bvh_de('LB1_guide'); zb = P['z_barra']
    C = Vector((0.0, 0.025, 0.0))
    def r_at(a, z):
        d = Vector((np.cos(a), np.sin(a), 0)); c = Vector((C.x, C.y, z)); m = 0.0
        for alvo, f in ((corpo, 0.010), (lb1, 0.0065)):
            h = alvo.ray_cast(c + d * 0.4, -d, 0.45)
            if h[0] is not None: m = max(m, (h[0] - c).dot(d) + f)
        return m
    A = [2 * np.pi * k / n for k in range(n)]
    def z_baixo(a):                       # mais curta na lateral (fenda arredondada), cheia na frente e nas costas
        lat = abs(np.cos(a)) ** 6
        return zb - desce + 0.022 * lat
    zs = [zb + sobe, zb + sobe * 0.5, zb, zb - desce * 0.33, zb - desce * 0.66, None]
    R = {}
    for k, a in enumerate(A):
        R[k] = max(r_at(a, z) for z in np.linspace(zb - desce, zb + sobe, 5))
    Rv = np.array([R[k] for k in range(n)])
    for _ in range(3): Rv = (np.roll(Rv, 1) + 2 * Rv + np.roll(Rv, -1)) / 4
    fil = []
    for z in zs:
        lin = []
        for k, a in enumerate(A):
            zz = z_baixo(a) if z is None else max(z, z_baixo(a) + 0.004) if z < zb else z
            d = Vector((np.cos(a), np.sin(a), 0))
            lin.append(bm.verts.new(Vector((C.x, C.y, zz)) + d * Rv[k]))
        fil.append(lin)
    # bainha: volta 1 cm por dentro
    dentro = [bm.verts.new(v.co + Vector((0, 0, 0.010)) - Vector((v.co.x - C.x, v.co.y - C.y, 0)).normalized() * 0.0025) for v in fil[-1]]
    fil.append(dentro)
    for a_, b_ in zip(fil[:-1], fil[1:]):
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = tag
    for i in range(n):
        e = bm.edges.get((fil[-2][i], fil[-2][(i + 1) % n]))
        if e: e.smooth = False


def tubo_var(bm, pts, raios, seg=14, achata=1.0, y0=None):
    """Tubo de raio variável ao longo de 'pts' (anéis perpendiculares), pontas fechadas; achatado em Y (laço de fita)."""
    aneis = []; u = None
    for i, p in enumerate(pts):
        a = pts[max(0, i - 1)]; c = pts[min(len(pts) - 1, i + 1)]; t = (c - a).normalized()
        u = Vector((0, 1, 0)) if u is None else u
        u = (u - t * u.dot(t)).normalized(); w = t.cross(u)
        anel = []
        for k in range(seg):
            ang = 2 * np.pi * k / seg
            q = p + (u * np.cos(ang) * achata + w * np.sin(ang)) * raios[i]
            anel.append(bm.verts.new(q))
        aneis.append(anel)
    fs = []
    for a_, c_ in zip(aneis[:-1], aneis[1:]):
        for k in range(seg): fs.append(bm.faces.new((a_[k], a_[(k + 1) % seg], c_[(k + 1) % seg], c_[k])))
    for anel, ponta in ((aneis[0], pts[0]), (aneis[-1], pts[-1])):
        cv = bm.verts.new(ponta)
        for k in range(seg): fs.append(bm.faces.new((anel[k], anel[(k + 1) % seg], cv)))
    return fs


def laco(bm, P, tag=T_LACO, larg=0.060):
    """Laço xadrez 3D no meio da frente, logo abaixo da gola: duas asas cheias (fita franzida no nó, abrindo e com a ponta
    redonda), nó no meio e duas pontinhas caindo. Achatado contra o peito, sem encostar nele (2 mm)."""
    sup = dt.bvh(bm)
    lay = bm.faces.layers.int.get('peca')
    zc = camisa.z_base(P, 1.5 * np.pi) - 0.020
    h = sup.ray_cast(Vector((0, -0.5, zc)), Vector((0, 1, 0)), 1.0)
    y0 = (h[0].y if h[0] is not None else -0.07) - 0.0075
    fs = []
    L = larg / 2
    for s in (1, -1):
        n = 12; pts = []; rs = []
        for i in range(n + 1):
            t = i / n
            x = s * (0.004 + (L - 0.004) * t)
            pts.append(Vector((x, y0, zc + 0.003 * np.sin(np.pi * t))))
            r = 0.0045 + 0.0095 * np.sin(min(1.0, t * 1.15) * np.pi / 2) ** 0.8
            if t > 0.85: r *= np.sqrt(max(0.05, 1 - ((t - 0.85) / 0.15) ** 2))
            rs.append(r)
        fs += tubo_var(bm, pts, rs, achata=0.42)
        tp = [Vector((s * 0.003, y0 - 0.002, zc - 0.004)), Vector((s * 0.009, y0 - 0.002, zc - 0.016)), Vector((s * 0.014, y0 - 0.001, zc - 0.026))]
        fs += tubo_var(bm, tp, [0.0042, 0.0050, 0.0040], achata=0.35)
    fs += tubo_var(bm, [Vector((0, y0 - 0.002, zc + 0.0075)), Vector((0, y0 - 0.0025, zc)), Vector((0, y0 - 0.002, zc - 0.0075))],
                   [0.0050, 0.0065, 0.0050], achata=0.75)
    for f in fs: f[lay] = tag


def arte_love(cor='#151515', W=1600, H=1300):
    """'LOVE' dos dois lados da gola, letras com o topo para o pescoço (como a estampa da foto). Caixa: x -0.13..0.13,
    z 0.97..1.18 (imagem 260 x 211 mm)."""
    from PIL import Image, ImageDraw, ImageFont
    F = r"D:/Pipa Verse/Pipa-Verse/tools/fachadas/fontes/LilitaOne-Regular.ttf"
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    x0, x1, z0, z1 = -0.13, 0.13, 0.97, 1.18
    px = lambda x, z: ((x - x0) / (x1 - x0) * W, (z1 - z) / (z1 - z0) * H)
    cz, R = 1.162, 0.074                   # centro do arco (pescoço) e raio
    f = ImageFont.truetype(F, int(0.017 / (x1 - x0) * W * 1.25))
    # como na foto: as duas palavras começam junto do laço e sobem para os ombros; à direita o topo das letras olha para
    # o pescoço, à esquerda para fora (a palavra da esquerda é a da direita girada 180°, nunca espelhada)
    for palavra, a0, a1, extra in (('LOVE', 248, 205, 180), ('LOVE', 292, 335, 0)):
        for i, ch in enumerate(palavra):
            a = np.radians(a0 + (a1 - a0) * (i + 0.5) / len(palavra))
            x, z = R * np.cos(a), cz + R * np.sin(a)
            li = Image.new('RGBA', (200, 200), (0, 0, 0, 0)); ImageDraw.Draw(li).text((100, 100), ch, font=f, fill=cor, anchor='mm')
            rot = np.degrees(a) + 90 + extra
            li = li.rotate(rot, resample=Image.BICUBIC)
            X, Y = px(x, z); im.alpha_composite(li, (int(X - 100), int(Y - 100)))
    im.save(ARTE + 'A11_love.png'); return ARTE + 'A11_love.png'


def _xadrez(A, u, v, cor_escura, cor_clara=(0.92, 0.92, 0.91, 1.0)):
    """Vichy: listras pretas nas duas direções; cruzamento preto, uma listra = cinza, sem listra = branco."""
    fu = A.math('LESS_THAN', A.math('FRACT', A.math('DIVIDE', u, XADREZ)), 0.5)
    fv = A.math('LESS_THAN', A.math('FRACT', A.math('DIVIDE', v, XADREZ)), 0.5)
    k = A.math('MULTIPLY', A.math('ADD', fu, fv), 0.5)          # 0, 0.5, 1
    m = A.n('ShaderNodeMix', data_type='RGBA'); A.l(k, m.inputs[0])
    m.inputs[6].default_value = cor_clara; m.inputs[7].default_value = cor_escura
    return m.outputs[2]


def regioes_moletom(V):
    def xadrez_barra(A, at, tag):
        X = _xyz(A)
        ang = A.math('ARCTAN2', A.math('SUBTRACT', X['Y'], 0.025), X['X'])
        return _xadrez(A, A.math('MULTIPLY', ang, 0.16), X['Z'], _lin('#141414'))
    def xadrez_laco(A, at, tag):
        X = _xyz(A)
        return _xadrez(A, A.math('MULTIPLY', A.math('ADD', X['X'], X['Z']), 0.7071), A.math('MULTIPLY', A.math('SUBTRACT', X['X'], X['Z']), 0.7071), _lin('#141414'))
    return [(lambda A, at, tag: eh(A, tag, T_XADREZ), xadrez_barra), (lambda A, at, tag: eh(A, tag, T_LACO), xadrez_laco)]


def cfg_moletom(V):
    import texturas as tx
    c = _lin(V)
    cfg = tx._ml(c, rib=(9,))                 # barra e punho: canelado pelo relevo contínuo (franzidos_moletom), sem degrau de face
    cfg['cores'].update({T_XADREZ: c, T_LACO: c}); cfg['rug'].update({T_XADREZ: 0.75, T_LACO: 0.70})
    cfg['sem_pesponto'] = [7, 8, T_LACO]
    cfg['estampas'] = [dict(arq=ARTE + 'A11_love.png', caixa=(-0.13, 0.13, 0.97, 1.18), tags=(0,))]
    return cfg


# ---------------------------------------------------------------- calça jeans
CALCA11 = dict(z_cos=0.832, folga=0.006, z_coxa=0.52, z_barra=0.110, r_coxa=0.064, r_barra=0.060, vao_entre_pernas=0.004,
               cos=0.034, barra_virada=0.045)


def calca11(P=CALCA11):
    bm = calca.base(P)
    jeans.achatar_virilha(bm)
    lay = bm.faces.layers.int.new('peca')
    shorts.cos_elastico(bm, P, lay)
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) > 0.5: continue
        for _ in range(8):
            cs = [v.co.copy() for v in l]; n = len(l)
            for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
        for v in l: v.co.z = P['z_barra']
    perna_reta(bm, P)
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) > 0.5: continue
        barra_virada(bm, l, P, lay)
    return bm


def perna_reta(bm, P, n_ang=72):
    """Na altura da barra virada a perna vira tubo reto (raio por ângulo = o maior da faixa): a barra por fora nunca é
    atravessada pelo jeans."""
    zt = P['z_barra'] + P['barra_virada'] + 0.02
    for lado in (1, -1):
        c0 = Vector((PERNA[lado][0], PERNA[lado][1], 0)); R = np.zeros(n_ang); vs = []
        for v in bm.verts:
            if v.co.z > zt or v.co.x * lado <= 0: continue
            d = Vector((v.co.x - c0.x, v.co.y - c0.y, 0)); a = np.arctan2(d.y, d.x) % (2 * np.pi)
            k = int(a / (2 * np.pi) * n_ang) % n_ang; R[k] = max(R[k], d.length); vs.append((v, d, a))
        for _ in range(3):
            R = np.maximum(R, (np.roll(R, 1) + np.roll(R, -1)) / 2)
        for _ in range(2): R = (np.roll(R, 1) + 2 * R + np.roll(R, -1)) / 4
        for v, d, a in vs:
            fk = a / (2 * np.pi) * n_ang; k = int(fk) % n_ang; g = fk - int(fk); rr = R[k] * (1 - g) + R[(k + 1) % n_ang] * g
            w = min(1.0, (zt - v.co.z) / 0.02)
            r = d.length; nr = r + (rr - r) * w
            q = c0 + d.normalized() * nr; v.co.x, v.co.y = q.x, q.y


def barra_virada(bm, laco, P, lay, tag=T_XADREZ, esp=0.0035):
    """Barra virada para fora (mostra o avesso xadrez): da boca sobe 'barra_virada' por fora da perna, com a dobra redonda
    embaixo, e a borda de cima volta 4 mm para dentro encostando na perna."""
    n = len(laco); H = P['barra_virada']
    lado = 1 if laco[0].co.x > 0 else -1; c0 = Vector((PERNA[lado][0], PERNA[lado][1], 0))
    D = [Vector((v.co.x - c0.x, v.co.y - c0.y, 0)).normalized() for v in laco]
    base = [v.co.copy() for v in laco]
    fil = [laco]
    for phi in (np.pi / 3, 2 * np.pi / 3, np.pi):              # dobra redonda na boca (para fora)
        fil.append([bm.verts.new(base[i] + D[i] * (esp / 2 * (1 - np.cos(phi))) - Vector((0, 0, esp / 2 * np.sin(phi)))) for i in range(n)])
    for t in (0.33, 0.66, 1.0):                                 # sobe por fora
        fil.append([bm.verts.new(base[i] + D[i] * esp + Vector((0, 0, H * t))) for i in range(n)])
    fil.append([bm.verts.new(base[i] + D[i] * (esp * 0.3) + Vector((0, 0, H + 0.0015))) for i in range(n)])   # borda de cima
    fil.append([bm.verts.new(base[i] + D[i] * (-0.0005) + Vector((0, 0, H - 0.004))) for i in range(n)])
    for a_, b_ in zip(fil[:-1], fil[1:]):
        for i in range(n):
            j = (i + 1) % n
            try:
                f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = tag
            except ValueError:
                pass


def regioes_calca(V):
    def xadrez(A, at, tag):
        X = _xyz(A)
        ax = A.math('SUBTRACT', A.math('ABSOLUTE', X['X']), 0.061)
        ang = A.math('ARCTAN2', A.math('SUBTRACT', X['Y'], 0.03), ax)
        return _xadrez(A, A.math('MULTIPLY', ang, 0.07), X['Z'], _lin('#141414'))
    def bolso(A, at, tag):                 # forro xadrez aparecendo na boca do bolso da frente (curva do jeans)
        X = _xyz(A)
        dx = A.math('DIVIDE', A.math('SUBTRACT', A.math('ABSOLUTE', X['X']), 0.142), 0.056)
        dz = A.math('DIVIDE', A.math('SUBTRACT', X['Z'], 0.835), 0.078)
        dentro = A.math('LESS_THAN', A.math('ADD', A.math('MULTIPLY', dx, dx), A.math('MULTIPLY', dz, dz)), 1.0)
        return A.math('MULTIPLY', A.math('MULTIPLY', dentro, A.math('LESS_THAN', X['Y'], 0.03)), eh(A, tag, 0))
    def xadrez_bolso(A, at, tag):
        X = _xyz(A); return _xadrez(A, X['X'], X['Z'], _lin('#141414'))
    return [(lambda A, at, tag: eh(A, tag, T_XADREZ), xadrez), (bolso, xadrez_bolso),
            (lambda A, at, tag: eh(A, tag, 3), _lin(V))]


def cfg_calca(V):
    import texturas as tx
    c = tx._jn(_lin('#1B2340'), _lin('#2E3A63'))
    c['cores'].update({T_XADREZ: _lin('#1B2340')}); c['rug'].update({3: 0.85, T_XADREZ: 0.75})
    c['sem_pesponto'] = [7, 3, T_XADREZ]
    c['canelado'] = dict(passo=0.0035, tags=(3,), forca=0.6)
    return c


def franzidos_moletom(P=MOL, amp=0.7):
    """Canelado da ribana da barra e dos punhos como relevo contínuo (borda reta na altura/na manga, não por face)."""
    zt = P['z_barra'] + P.get('barra', 0.060); sp = P['manga_fim'] - P.get('punho', 0.055)
    S, axv, L = camisa.eixo_braco(1); e1, e2 = camisa._base_braco(axv)
    def f(A, at, tag):
        X = _xyz(A)
        bar = A.math('MULTIPLY', A.math('MULTIPLY', ali_1._onda(A, A.math('SUBTRACT', X['Y'], 0.025), X['X'], 8),
                                         A.math('SUBTRACT', 1.0, ali_1._rampa(A, X['Z'], zt - 0.001, zt + 0.001))),
                     ali_1._rampa(A, at('a1_r'), 0.15, 0.18))
        px = A.n('ShaderNodeCombineXYZ'); A.l(A.math('ABSOLUTE', X['X']), px.inputs['X']); A.l(X['Y'], px.inputs['Y']); A.l(X['Z'], px.inputs['Z'])
        rel = A.n('ShaderNodeVectorMath', operation='SUBTRACT'); A.l(px.outputs[0], rel.inputs[0]); rel.inputs[1].default_value = tuple(float(c) for c in S)
        d1 = A.n('ShaderNodeVectorMath', operation='DOT_PRODUCT'); A.l(rel.outputs[0], d1.inputs[0]); d1.inputs[1].default_value = tuple(float(c) for c in e1)
        d2 = A.n('ShaderNodeVectorMath', operation='DOT_PRODUCT'); A.l(rel.outputs[0], d2.inputs[0]); d2.inputs[1].default_value = tuple(float(c) for c in e2)
        pun = A.math('MULTIPLY', A.math('MULTIPLY', ali_1._onda(A, d2.outputs['Value'], d1.outputs['Value'], 6),
                                         ali_1._rampa(A, at('a1_s'), sp - 0.001, sp + 0.001)),
                     A.math('SUBTRACT', 1.0, ali_1._rampa(A, at('a1_r'), 0.09, 0.12)))
        return A.math('MULTIPLY', A.math('MULTIPLY', A.math('ADD', bar, pun), eh(A, tag, 0, 11, 12)), amp)
    return [f]


def assar(nome, var, tipo):
    if tipo == 'moletom':
        ali_1.atributos_jaqueta(bpy.data.objects[nome])
        ali_1.fazer(nome, cfg_moletom(VAR11[var]), regioes_moletom(VAR11[var]), franzidos_moletom())
    else: ali_1.fazer(nome, cfg_calca(VAR11[var]), regioes_calca(VAR11[var]), ali_1.franzidos_calca(dict(ali_1.CALCA, z_barra=-1, punho=0)))
