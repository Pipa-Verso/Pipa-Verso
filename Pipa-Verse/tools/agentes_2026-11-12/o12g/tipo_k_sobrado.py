# O12G — tipo K "sobrado histórico" (fachada de azulejo azul, cantaria branca, vãos em arco com bandeira em leque,
# platibanda com balaústres, telhado de 4 águas). Low poly (alvo ≤ 3 mil tri). Roda no Blender aberto (MCP).
# Usa Malha/Fachada/materiais do gerador_predios.py (dicionário g) e cria 3 texturas novas em o12g/texturas.
import bpy, math, numpy as np, os
from mathutils import Vector

BASE = r'D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g'
g = {}; exec(open(BASE + '/gerador_predios.py', encoding='utf-8').read(), g)
t = {}; exec(open(BASE + '/texturas_predios.py', encoding='utf-8').read().split("N = 1024\n# ---------- REBOCO")[0], t)
salvar, ruido, normal_de_altura = t['salvar'], t['ruido'], t['normal_de_altura']
N = 1024


def texturas_k():
    yy, xx = np.mgrid[0:N, 0:N]
    # ---- azulejo 15 cm (1,2 m por textura = 8 x 8 peças de 128 px), azul cobalto com desenho branco e rejunte ----
    c = 128; gx, gy = xx % c, yy % c
    u = (gx - c / 2) / (c / 2); v = (gy - c / 2) / (c / 2)
    r = np.sqrt(u * u + v * v); ang = np.arctan2(v, u)
    flor = (np.abs(r - 0.55 - 0.12 * np.cos(4 * ang)) < 0.07) | (r < 0.14) | ((np.abs(np.abs(u) - np.abs(v)) < 0.05) & (r > 0.75))
    base = np.array([0.13, 0.19, 0.55]); branco = np.array([0.55, 0.62, 0.85])   # cobalto; desenho discreto (de longe lê como azul liso)
    cor = np.where(flor[..., None], branco * 0.92, base)
    cor = cor * (0.92 + 0.08 * np.random.default_rng(5).random((N // c, N // c))[yy // c, xx // c])[..., None]
    rej = (gx < 3) | (gy < 3)
    cor = np.where(rej[..., None], np.array([0.80, 0.80, 0.78]), cor)
    desg = np.clip(ruido(N, 4, 4, 51) - 0.62, 0, 1) * 1.6
    cor = cor * (1 - desg[..., None] * 0.25) + desg[..., None] * 0.12
    salvar('LP_azulejo_cor', cor)
    bord = np.minimum(np.minimum(gx, c - gx), np.minimum(gy, c - gy)) / 6.0
    salvar('LP_azulejo_normal', normal_de_altura(np.clip(bord, 0, 1), 5.0), nao_cor=True)
    # ---- telha colonial envelhecida (canal) ----
    onda = 0.5 + 0.5 * np.sin(xx / N * 2 * np.pi * 22)
    fiada = ((yy % 64) < 6)
    tc = np.array([0.36, 0.27, 0.22]) * (0.85 + 0.25 * onda)[..., None]           # telha colonial velha, escurecida
    musgo = np.clip(ruido(N, 4, 3, 61) - 0.45, 0, 1)[..., None]
    tc = tc * (1 - musgo) + np.array([0.25, 0.28, 0.18]) * musgo
    tc = np.where(fiada[..., None], tc * 0.55, tc)
    salvar('LP_telha_colonial_cor', tc)
    salvar('LP_telha_colonial_normal', normal_de_altura(onda - fiada * 0.6, 25.0), nao_cor=True)
    # ---- atlas colonial 2x2 (512 px): 0 porta-janela em arco, 1 janela em arco, 2 porta de madeira em arco, 3 balaústre ----
    C = 512; A = np.zeros((N, N, 3)); H = np.zeros((N, N)); M = np.zeros((N, N, 3)); M[..., 1] = 0.6
    Y, X = np.mgrid[0:C, 0:C]
    azul = np.array([0.20, 0.27, 0.62]); cant = np.array([0.88, 0.88, 0.86])

    def vao_arco(cel, tipo):
        r0, c0 = divmod(cel, 2); sy, sx = slice(r0 * C, (r0 + 1) * C), slice(c0 * C, (c0 + 1) * C)
        img = np.zeros((C, C, 3)) + azul; h = np.zeros((C, C)); m = np.zeros((C, C, 3)); m[..., 1] = 0.5
        cx = C / 2; ra = C * 0.36; topo = C * 0.06 + ra             # centro do arco (y)
        dentro = ((X - cx) ** 2 + (Y - topo) ** 2 < ra ** 2) | ((Y >= topo) & (np.abs(X - cx) < ra))
        mold = ((X - cx) ** 2 + (Y - topo) ** 2 < (ra + 30) ** 2) | ((Y >= topo) & (np.abs(X - cx) < ra + 30))
        img[mold] = cant; h[mold] = 0.7
        vao = dentro & (Y < C - 8)
        if tipo in ('pjanela', 'janela'):
            vid = np.array([0.06, 0.07, 0.08]) + (ruido(C, 3, 2, 70 + cel)[..., None] - 0.5) * 0.08
            img[vao] = vid[vao]; m[vao, 1] = 0.1
            # bandeira em leque (meio círculo) com raios brancos
            leque = vao & (Y < topo)
            ang = np.arctan2(topo - Y, X - cx); rr = np.sqrt((X - cx) ** 2 + (Y - topo) ** 2)
            raios = leque & ((np.abs(np.sin(ang * 7)) < 0.18) | (np.abs(rr - ra * 0.45) < 6) | (rr < ra * 0.12))
            img[raios] = cant; h[raios] = 0.5
            # caixilho em grade abaixo do leque
            grade = vao & (Y >= topo) & (((X - (cx - ra)) % (2 * ra / 4) < 8) | ((Y - topo) % 58 < 8))
            img[grade] = cant; h[grade] = 0.5
            if tipo == 'pjanela':
                bx = vao & (Y > C * 0.80); img[bx] = np.array([0.80, 0.80, 0.78]); h[bx] = 0.3
        else:  # porta/veneziana de madeira (verde escuro) com almofadas
            img[vao] = np.array([0.10, 0.20, 0.14]); m[vao, 1] = 0.7
            lam = vao & (Y > topo) & ((Y % 22) < 4); img[lam] = np.array([0.05, 0.11, 0.08]); h[lam] = 0.2
            leque = vao & (Y < topo)
            img[leque] = np.array([0.06, 0.07, 0.08]); m[leque, 1] = 0.1
        # peitoril/soleira de cantaria
        img[C - 10:] = cant; h[C - 10:] = 0.6
        A[sy, sx] = img; H[sy, sx] = h; M[sy, sx] = m

    vao_arco(0, 'pjanela'); vao_arco(1, 'janela'); vao_arco(2, 'porta')
    # balaustrada (célula 3): fundo do telhado escuro + balaústres brancos, corrimão e base
    sy, sx = slice(C, 2 * C), slice(C, 2 * C)
    img = np.zeros((C, C, 3)) + np.array([0.30, 0.30, 0.30]); h = np.zeros((C, C))
    perfil = 18 + 10 * np.sin(np.linspace(0, np.pi, C)) ** 2 - 8 * np.sin(np.linspace(0, 3 * np.pi, C)) ** 2
    for x0 in range(32, C, 64):
        for y in range(70, C - 70):
            w = int(perfil[y]); img[y, x0 - w // 2:x0 + w // 2] = cant; h[y, x0 - w // 2:x0 + w // 2] = 0.8
    img[:70] = cant; h[:70] = 1.0; img[C - 70:] = cant; h[C - 70:] = 1.0
    A[sy, sx] = img; H[sy, sx] = h
    salvar('LP_colonial_atlas_cor', A)
    salvar('LP_colonial_atlas_normal', normal_de_altura(H, 4.0), nao_cor=True)
    M[..., 2] = 0
    salvar('LP_colonial_atlas_mascara', M, nao_cor=True)


def uv2(cel, folga=3 / 1024):
    r, c = divmod(cel, 2)
    u0, u1 = c / 2 + folga, (c + 1) / 2 - folga; v1, v0 = 1 - r / 2 - folga, 1 - (r + 1) / 2 + folga
    return [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]


def vao_k(M, F, a0, a1, z0, z1, cel, prof=0.10):
    """Vão rebaixado: requadro de cantaria + fundo com a célula do atlas colonial (de longe: só o fundo chapado)."""
    P = F.p
    if M.lod:
        M.face([P(a0, z0, 0.01), P(a1, z0, 0.01), P(a1, z1, 0.01), P(a0, z1, 0.01)], 'colonial', uv2(cel)); return
    M.face([P(a0, z0, 0), P(a0, z0, -prof), P(a0, z1, -prof), P(a0, z1, 0)], 'reboco')
    M.face([P(a1, z0, -prof), P(a1, z0, 0), P(a1, z1, 0), P(a1, z1, -prof)], 'reboco')
    M.face([P(a0, z1, 0), P(a0, z1, -prof), P(a1, z1, -prof), P(a1, z1, 0)], 'reboco')
    M.face([P(a0, z0, -prof), P(a0, z0, 0), P(a1, z0, 0), P(a1, z0, -prof)], 'reboco')
    M.face([P(a0, z0, -prof), P(a1, z0, -prof), P(a1, z1, -prof), P(a0, z1, -prof)], 'colonial', uv2(cel))


def sobrado(nome, W, D, H, cor_cantaria='branco', col=None, local=(0, 0, 0), lod=0):
    """Sobrado de 2 pavimentos. W x D pegada; H até a cumeeira do telhado (platibanda esconde parte do telhado)."""
    if not bpy.data.images.get('LP_azulejo_cor'):
        texturas_k()
    mats = g['materiais'](cor_cantaria, 'past_branca')
    mats['azulejo'] = g['_mat_tex']('LP_Azulejo_Azul', 'LP_azulejo_cor', 'LP_azulejo_normal', (1, 1, 1), 0.25, 0.7)
    mats['colonial'] = g['_mat_tex']('LP_Colonial_Atlas', 'LP_colonial_atlas_cor', 'LP_colonial_atlas_normal', (1, 1, 1), 0.4, 1.0, mascara='LP_colonial_atlas_mascara')
    mats['telha_col'] = g['_mat_tex']('LP_Telha_Colonial', 'LP_telha_colonial_cor', 'LP_telha_colonial_normal', (1, 1, 1), 0.8, 0.8)
    g['ESCALA_UV']['azulejo'] = 1.2; g['ESCALA_UV']['telha_col'] = 2.5
    M = g['Malha'](mats); M.lod = lod
    Fac = g['Fachada']
    e = 0.12                                   # pilastra/moldura saliente
    # tudo DENTRO da pegada: a cimalha projeta 0,22 m e o balcão da frente 0,55 m -> o corpo recua isso
    x0, x1, y0, y1 = -W / 2 + 0.22, W / 2 - 0.22, -D / 2 + 0.6, D / 2 - 0.22
    Wc, Dc = x1 - x0, y1 - y0
    zb = 0.45                                  # embasamento de cantaria
    hr = min(1.4, 0.15 * min(Wc, Dc))          # altura do telhado de 4 águas (cumeeira = H)
    zp = H - hr                                # topo da cimalha / base da balaustrada e do telhado
    zc = min(zp + 0.9, H)                      # topo da platibanda
    h1 = zb + (zp - 0.35 - zb) / 2             # piso do sobrado
    fach = {'frente': Fac((x0, y0, 0), (1, 0, 0), (0, -1, 0), Wc), 'dir': Fac((x1, y0, 0), (0, 1, 0), (1, 0, 0), Dc),
            'fundo': Fac((x1, y1, 0), (-1, 0, 0), (0, 1, 0), Wc), 'esq': Fac((x0, y1, 0), (0, -1, 0), (-1, 0, 0), Dc)}
    for lado, F in fach.items():
        L = F.L
        n = max(3, int((L - 1.2) // 2.05)); passo = (L - 1.2) / n; meio = n // 2
        # embasamento, faixa entre pisos e cimalha (cantaria branca), azulejo nos panos
        F.quad(M, 0, L, 0, zb, 'reboco', lod1=True)
        if M.lod: F.quad(M, 0, L, zb, zp, 'azulejo', lod1=True)   # longe: pano inteiro
        a_prev = 0.0
        F.caixa_saliente(M, 0, L, zb - 0.05, zb, 0, e, 'reboco')
        F.caixa_saliente(M, 0, L, h1 - 0.15, h1 + 0.15, 0, e, 'reboco')
        F.caixa_saliente(M, 0, L + e + 0.10, zp - 0.35, zp, 0, e + 0.10, 'reboco')     # cimalha (cada fachada cobre só o seu canto)
        # platibanda com balaústres (frente) + cunhais
        nb = max(1, round(L / 2.4)); sb = L / nb                                       # balaustrada em módulos de ~2,4 m
        for j in range(nb):
            F.quad(M, j * sb, (j + 1) * sb, zp, zc, 'colonial', uv=uv2(3), lod1=True)
        F.caixa_saliente(M, 0, L, zc, zc + 0.12, 0, 0.06, 'reboco')                # coroamento
        for a in (0.0, L - 0.55):                                                      # cunhais (pilastras de canto)
            F.caixa_saliente(M, a, a + 0.55, zb, zp - 0.35, 0, e, 'reboco')
        for i in range(n):
            c = 0.6 + passo * (i + 0.5)
            larg = 1.15 if i != meio else 1.4
            # térreo: portas em arco (madeira), a do meio é a entrada (porta-janela com vidro)
            cel0 = 0 if (i == meio and lado == 'frente') else 2
            vao_k(M, F, c - larg / 2, c + larg / 2, zb + 0.05, min(zb + 3.3, h1 - 0.35), cel0)
            # sobrado: porta-janela em arco na frente (balcão), janela em arco nas laterais/fundo
            cel1 = 0 if (lado == 'frente' and i == meio) else 1      # só a do meio da frente é porta-janela de balcão
            z1a = h1 + 0.2 if cel1 == 0 else h1 + 0.45
            vao_k(M, F, c - larg / 2, c + larg / 2, z1a, zp - 0.5, cel1)
            if not M.lod:  # pano de azulejo em volta dos vãos (com furo de verdade, para o rebaixo aparecer)
                b0, b1 = c - larg / 2, c + larg / 2; g0, g1 = zb + 0.05, min(zb + 3.3, h1 - 0.35)
                F.quad(M, a_prev, b0, zb, zp, 'azulejo', lod1=True)
                for za_, zb_ in ((zb, g0), (g1, z1a), (zp - 0.5, zp)):
                    F.quad(M, b0, b1, za_, zb_, 'azulejo', lod1=True)
                a_prev = b1
            if cel1 == 0 and not lod:  # balcão de ferro (guarda-corpo do gerador) sobre consolo de cantaria
                F.caixa_saliente(M, c - larg / 2 - 0.15, c + larg / 2 + 0.15, h1 + 0.17, h1 + 0.3, 0, 0.55, 'reboco')
                g['_guarda'](M, F, c - larg / 2 - 0.15, c + larg / 2 + 0.15, h1 + 0.3, 0.55, 0.95)
        if not M.lod: F.quad(M, a_prev, L, zb, zp, 'azulejo', lod1=True)
        # pilastras ladeando a entrada do meio na frente
        if lado == 'frente':
            c = 0.6 + passo * (meio + 0.5)
            for a in (c - 1.35, c + 1.0):
                F.caixa_saliente(M, a, a + 0.35, zb, zp - 0.35, 0, e, 'reboco')
    # laje atrás da platibanda e telhado de 4 águas (telha colonial)
    ins = 0.35
    a0, a1, b0, b1 = x0 + ins, x1 - ins, y0 + ins, y1 - ins
    for (p, q) in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))):  # face interna da platibanda
        M.face([(q[0], q[1], zp), (p[0], p[1], zp), (p[0], p[1], zc), (q[0], q[1], zc)], 'reboco')
    zs_ = zp - 0.05   # laje: só o anel visível entre a platibanda e o beiral (nada embaixo do telhado)
    for q in (((x0, y0), (x1, y0), (a1, b0), (a0, b0)), ((x1, y0), (x1, y1), (a1, b1), (a1, b0)),
              ((x1, y1), (x0, y1), (a0, b1), (a1, b1)), ((x0, y1), (x0, y0), (a0, b0), (a0, b1))):
        M.face([(p_[0], p_[1], zs_) for p_ in q], 'concreto')
    cum = min(Wc, Dc) * 0.25
    r0, r1 = (a0 + cum, (b0 + b1) / 2), (a1 - cum, (b0 + b1) / 2)
    if Wc < Dc:
        r0, r1 = ((a0 + a1) / 2, b0 + cum), ((a0 + a1) / 2, b1 - cum)
    zt = zp - 0.05
    M.face([(a0, b0, zt), (a1, b0, zt), (r1[0], r1[1], H), (r0[0], r0[1], H)], 'telha_col')
    M.face([(a1, b1, zt), (a0, b1, zt), (r0[0], r0[1], H), (r1[0], r1[1], H)], 'telha_col')
    M.face([(a1, b0, zt), (a1, b1, zt), (r1[0], r1[1], H)], 'telha_col')
    M.face([(a0, b1, zt), (a0, b0, zt), (r0[0], r0[1], H)], 'telha_col')
    ob = M.objeto(nome, col or bpy.context.scene.collection)
    ob.location = Vector(local)
    xs = [v.co.x for v in ob.data.vertices]; ys = [v.co.y for v in ob.data.vertices]; zs = [v.co.z for v in ob.data.vertices]
    ob['o12g_tipo'] = 'K'; ob['o12g_corpo'] = [x0, x1, y0, y1, 0.0, zc]
    ob['o12g_caixa'] = f'{max(xs) - min(xs):.2f} x {max(ys) - min(ys):.2f} x {max(zs) - min(zs):.2f} (min z {min(zs):.2f})'
    return ob
