# FASE 4 — pátio das equipes (frente esquerda) e blocos de apoio (frente direita), no nível da rua (z 0,15),
# muros de arrimo com mural nas laterais da plataforma, escadas próprias do pátio/apoio até a plataforma (0,27 × 0,1875),
# muro + guarda no anel da frente. Portas/janelas reaproveitadas do mapa aprovado (AbGLB_*).
import bpy, bmesh, sys, importlib, math, random
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
import arena_lib as L; importlib.reload(L)
import arena_arco as AR; importlib.reload(AR)
from arena_lib import *
from arena_arco import *

apagar(colecoes=("05_Patio_Equipes", "06_Apoio", "08_Muros"))
c_pa = colecao("05_Patio_Equipes"); c_ap = colecao("06_Apoio"); c_mu = colecao("08_Muros")
Z0 = CALC_Z


def abertura(nome, malha, col, x, y, z, rot_z, pai):
    """instancia porta/janela do mapa aprovado (malha compartilhada); frente local −Y vira para rot_z"""
    me = bpy.data.meshes.get(malha)
    if me is None: return None
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob)
    ob.location = (x, y, z); ob.rotation_euler = (0, 0, math.radians(rot_z))
    if pai is not None: pendurar(ob, pai)
    return ob


def galpao(nome, col, x0, x1, y0, y1, h, cor_parede, telhado, pai, aberto="s", semente=0):
    """galpão: 3 paredes + pilares no lado aberto, telhado de 1 água (telha cinza ondulada ou telha laranja)"""
    raiz = empty(nome, ((x0 + x1) / 2, (y0 + y1) / 2, Z0), col, pai)
    e = 0.2; b_ = 0.6
    zf, zt = Z0 + h + 0.6, Z0 + h + 0.1          # telhado: alto no lado aberto, baixo atrás (face de baixo da telha)
    def z_telhado(x, y):
        """altura da face de BAIXO do telhado no ponto (x, y): pilares e paredes encostam nela (sustentam o telhado)"""
        if aberto in "sn":
            ya, yb = y0 - b_, y1 + b_; za, zb = (zf, zt) if aberto == "s" else (zt, zf)
            return za + (zb - za) * (y - ya) / (yb - ya)
        xa, xb = x0 - b_, x1 + b_; za, zb = (zf, zt) if aberto == "o" else (zt, zf)
        return za + (zb - za) * (x - xa) / (xb - xa)
    def caixa_ate_telhado(a, b, c, d, mi):
        cs = ((a, c), (b, c), (b, d), (a, d))
        vs = [bm.verts.new((x, y, Z0)) for x, y in cs] + [bm.verts.new((x, y, z_telhado(x, y))) for x, y in cs]
        for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            f = bm.faces.new([vs[i] for i in q]); f.material_index = mi
    bm = bmesh.new()
    lados = {"s": (x0, x1, y0, y0 + e), "n": (x0, x1, y1 - e, y1), "o": (x0, x0 + e, y0, y1), "l": (x1 - e, x1, y0, y1)}
    for k, (a, b, c, d) in lados.items():
        if k == aberto:
            n = max(2, round((b - a if k in "sn" else d - c) / 4.0))
            for i in range(n + 1):
                if k in "sn":
                    xx = a + (b - a) * i / n; caixa_ate_telhado(xx - 0.15, xx + 0.15, c - 0.05, d + 0.05, 1)
                else:
                    yy = c + (d - c) * i / n; caixa_ate_telhado(a - 0.05, b + 0.05, yy - 0.15, yy + 0.15, 1)
            # viga de borda sob o telhado, apoiada nos pilares
            if k in "sn":
                vs = [bm.verts.new(v) for v in ((a, c - 0.1, z_telhado(a, c - 0.1) - 0.3), (b, c - 0.1, z_telhado(b, c - 0.1) - 0.3), (b, d + 0.1, z_telhado(b, d + 0.1) - 0.3), (a, d + 0.1, z_telhado(a, d + 0.1) - 0.3))]
            else:
                vs = [bm.verts.new(v) for v in ((a - 0.1, c, z_telhado(a - 0.1, c) - 0.3), (b + 0.1, c, z_telhado(b + 0.1, c) - 0.3), (b + 0.1, d, z_telhado(b + 0.1, d) - 0.3), (a - 0.1, d, z_telhado(a - 0.1, d) - 0.3))]
            top = [bm.verts.new((v.co.x, v.co.y, v.co.z + 0.3)) for v in vs]
            for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
                f = bm.faces.new([(vs + top)[i] for i in q]); f.material_index = 1
        else:
            caixa_ate_telhado(a, b, c, d, 0)
    objeto(nome + "_Paredes", bm, [mat(cor_parede), mat("concreto")], col, raiz)
    # telhado: inclinado para trás, com beiral de 0,6 m (face de baixo = z_telhado)
    bm = bmesh.new()
    if aberto in "sn":
        ya, yb = (y0 - b_, y1 + b_)
        za, zb = (zf, zt) if aberto == "s" else (zt, zf)
        vs = [bm.verts.new(v) for v in ((x0 - b_, ya, za), (x1 + b_, ya, za), (x1 + b_, yb, zb), (x0 - b_, yb, zb),
                                          (x0 - b_, ya, za + 0.15), (x1 + b_, ya, za + 0.15), (x1 + b_, yb, zb + 0.15), (x0 - b_, yb, zb + 0.15))]
    else:
        xa, xb = (x0 - b_, x1 + b_)
        za, zb = (zf, zt) if aberto == "o" else (zt, zf)
        vs = [bm.verts.new(v) for v in ((xa, y0 - b_, za), (xb, y0 - b_, zb), (xb, y1 + b_, zb), (xa, y1 + b_, za),
                                          (xa, y0 - b_, za + 0.15), (xb, y0 - b_, zb + 0.15), (xb, y1 + b_, zb + 0.15), (xa, y1 + b_, za + 0.15))]
    for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        bm.faces.new([vs[i] for i in q])
    # ondulação: frisos finos no telhado
    if telhado == "telha_cinza":
        n = int((x1 - x0 + 2 * b_) / 0.5) if aberto in "sn" else int((y1 - y0 + 2 * b_) / 0.5)
        for i in range(n):
            if aberto in "sn":
                xx = x0 - b_ + 0.25 + i * 0.5
                v = [bm.verts.new(p) for p in ((xx - 0.05, ya, za + 0.15), (xx + 0.05, ya, za + 0.15), (xx + 0.05, yb, zb + 0.15), (xx - 0.05, yb, zb + 0.15),
                                                (xx - 0.05, ya, za + 0.21), (xx + 0.05, ya, za + 0.21), (xx + 0.05, yb, zb + 0.21), (xx - 0.05, yb, zb + 0.21))]
            else:
                yy = y0 - b_ + 0.25 + i * 0.5
                v = [bm.verts.new(p) for p in ((xa, yy - 0.05, za + 0.15), (xb, yy - 0.05, zb + 0.15), (xb, yy + 0.05, zb + 0.15), (xa, yy + 0.05, za + 0.15),
                                                (xa, yy - 0.05, za + 0.21), (xb, yy - 0.05, zb + 0.21), (xb, yy + 0.05, zb + 0.21), (xa, yy + 0.05, za + 0.21))]
            for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
                bm.faces.new([v[i] for i in q])
    objeto(nome + "_Telhado", bm, mat(telhado), col, raiz)
    # bancadas e caixas de equipamento dentro
    rnd = random.Random(semente); bm = bmesh.new()
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    for i in range(3):
        bx = rnd.uniform(x0 + 1.5, x1 - 1.5); by = rnd.uniform(y0 + 1.5, y1 - 1.5)
        bm_caixa(bm, bx - 0.4, bx + 0.4, by - 0.4, by + 0.4, Z0, Z0 + 0.8, 0)
    bm_caixa(bm, cx - 2.0, cx + 2.0, (y1 - 1.2) if aberto == "s" else y0 + 0.4, (y1 - 0.4) if aberto == "s" else y0 + 1.2, Z0, Z0 + 0.9, 1)
    objeto(nome + "_Equipamento", bm, [mat("caixa"), mat("madeira")], col, raiz)
    return raiz


def predio(nome, col, x0, x1, y0, y1, andares, cor_faixa, pai, frente="o", semente=0):
    """bloco de apoio em concreto: andares de 3,2 m, platibanda, faixa de cor/mural, porta na frente, janelas, máquinas de AC no teto"""
    raiz = empty(nome, ((x0 + x1) / 2, (y0 + y1) / 2, Z0), col, pai)
    H = andares * 3.2
    bm = bmesh.new()
    bm_caixa(bm, x0, x1, y0, y1, Z0, Z0 + H, 0)
    # platibanda (anel de 0,25 × 0,9)
    # escada de agarrar na face leste (sem portas/janelas), no meio; vão de 0,62 m na platibanda em cima dela
    ye = (y0 + y1) / 2; vao = AGARRAR_VAO / 2
    for a, b, c, d in ((x0, x1, y0, y0 + 0.25), (x0, x1, y1 - 0.25, y1), (x0, x0 + 0.25, y0, y1),
                       (x1 - 0.25, x1, y0, ye - vao), (x1 - 0.25, x1, ye + vao, y1)):
        bm_caixa(bm, a, b, c, d, Z0 + H, Z0 + H + 0.9, 0)
    # laje saliente (marquise) sobre a porta
    objeto(nome + "_Corpo", bm, mat("concreto"), col, raiz)
    rnd = random.Random(semente)
    bm = bmesh.new(); mats = [mat("concreto_escuro"), mat("aco")]
    for i in range(rnd.randint(2, 4)):
        ax = rnd.uniform(x0 + 1.5, x1 - 4.0); ay = rnd.uniform(y0 + 1.5, y1 - 1.5)   # longe da chegada da escada
        bm_caixa(bm, ax - 0.7, ax + 0.7, ay - 0.5, ay + 0.5, Z0 + H, Z0 + H + 1.0, 1)
    objeto(nome + "_Maquinas", bm, mats, col, raiz)
    # fachada da frente: faixa colorida vertical + mural, porta, janelas
    if frente in "ol":
        xf = x0 if frente == "o" else x1; sinal = -1 if frente == "o" else 1; rot = -90 if frente == "o" else 90
        bm = bmesh.new()
        yc = y0 + (y1 - y0) * 0.3
        bm_caixa(bm, xf + sinal * 0.0 - (0.08 if sinal > 0 else 0), xf + (0.08 if sinal > 0 else 0) - (0 if sinal > 0 else -0.0), yc - 1.6, yc + 1.6, Z0, Z0 + H + 0.9, 0)
        objeto(nome + "_Faixa", bm, mat(cor_faixa), col, raiz)
        # marquise
        bm = bmesh.new(); ym = y0 + (y1 - y0) * 0.6
        xa, xb = sorted((xf, xf + sinal * 1.6)); bm_caixa(bm, xa, xb, ym - 1.6, ym + 1.6, Z0 + 2.7, Z0 + 2.9, 0)
        objeto(nome + "_Marquise", bm, mat("concreto"), col, raiz)
        abertura(nome + "_Porta", "AbGLB_porta_loja", col, xf + sinal * 0.05, ym, Z0, rot, raiz)
        # janelas por andar
        for a in range(andares):
            for t in (0.12, 0.85):
                abertura(nome + f"_Janela_{a}_{t}", "AbGLB_janela_predio", col, xf + sinal * 0.05, y0 + (y1 - y0) * t, Z0 + 1.1 + a * 3.2, rot, raiz)
        # mural lateral (lado sul)
    mural(nome + "_Mural", col, (x1, y0), (x0, y0), Z0 + 0.4, Z0 + min(H, 5.5), raiz, esp=0.05, semente=semente + 90)
    escada_agarrar(nome + "_EscadaAgarrar", col, x1, ye, 1.0, 0.0, Z0, Z0 + H, raiz)
    raiz["andares"] = andares; raiz["reserva_interior"] = True
    return raiz


# ================================================================ muros de arrimo laterais da plataforma com mural
raiz_m = empty("Muros", (0, 0, 0), c_mu)
import arena_lib as _L
BORDA = [(-41, -95), (41, -95)] + elipse(EXT_A, EXT_B, -62, 242, 76)[:-1] + [(EXT_A * math.cos(math.radians(242)), EXT_B * math.sin(math.radians(242)))]
BORDA = anti_horario(BORDA)
# mural em todas as faces externas do muro de arrimo (face voltada para fora: polígono anti-horário → normal à direita)
for k in range(len(BORDA)):
    p0, p1 = BORDA[k], BORDA[(k + 1) % len(BORDA)]
    if abs(p0[1] + 95) < 0.01 and abs(p1[1] + 95) < 0.01: continue     # frente do terraço dos portões
    mural(f"Muro_Mural_{k:02d}", c_mu, p1, p0, Z0 + 0.3, PLAT - 0.2, raiz_m, esp=0.04, semente=200 + k)
# guarda no alto do muro em toda a volta, com vãos nas chegadas de escadas (pátio, apoio, portão norte) e no terraço dos portões
VAOS = [(-91.5, -60.5, 3.2), (91.5, -60.5, 3.2), (0.0, 97.6, 16.6)]   # (x, y, largura)
def no_vao(p):
    return any(math.hypot(p[0] - vx, p[1] - vy) < w / 2 for vx, vy, w in VAOS) or (abs(p[1] + 95) < 0.3 and abs(p[0]) <= 41.2)
pts_borda = reamostrar([(x, y) for x, y in BORDA], 0.75)
trecho = []; nt = 0
for p in pts_borda + [pts_borda[0]]:
    if no_vao(p):
        if len(trecho) > 1:
            guarda(f"Muro_Guarda_{nt:02d}", c_mu, [(x, y, PLAT) for x, y in trecho], raiz_m, altura=1.05, passo=1.5); nt += 1
        trecho = []
    else:
        trecho.append(p)
if len(trecho) > 1:
    guarda(f"Muro_Guarda_{nt:02d}", c_mu, [(x, y, PLAT) for x, y in trecho], raiz_m, altura=1.05, passo=1.5)
# mureta baixa (0,6) com guarda entre o passeio do anel e o pátio da frente (frente da arena), com 3 aberturas
aberturas = [(-104, -98), (-93, -87), (-82, -76)]   # graus — aberturas em frente aos portões
bm = bmesh.new()
segs = [(212, 256), (264, 266.5), (273.5, 276), (284, 328)]
for ga, gb in segs:
    loft_arco(bm, ANEL_A, ANEL_B, ga, gb, max(2, int((gb - ga) / 1.5)), [(0.0, PLAT), (0.3, PLAT), (0.3, PLAT + 0.6), (0.0, PLAT + 0.6)], 0)
objeto("Anel_Mureta_frente", bm, mat("concreto"), c_mu, raiz_m)
for i, (ga, gb) in enumerate(segs):
    n = max(2, int((gb - ga) / 1.5))
    pts = [(*ponto_arco(ANEL_A, ANEL_B, ga + (gb - ga) * j / n, 0.15), PLAT + 0.6) for j in range(n + 1)]
    guarda(f"Anel_Guarda_frente_{i}", c_mu, pts, raiz_m, altura=0.45, passo=1.5)
# guarda baixa (1,05) entre o gramado e o passeio, exceto nas frentes das plataformas e nas pontas das arquibancadas
for i, (ga, gb) in enumerate(((95, 265), (275, 445))):
    n = int((gb - ga) / 1.5)
    pts = [(*ponto_arco(CAMPO_A, CAMPO_B, ga + (gb - ga) * j / n, 1.6), PLAT) for j in range(n + 1)]
    guarda(f"Campo_Guarda_{i}", c_mu, pts, raiz_m, altura=1.05, passo=1.5)

# ================================================================ pátio das equipes (x −165..−92, y −125..−20)
raiz_p = empty("Patio_Equipes", (-121, -68, Z0), c_pa)
# piso do pátio em placas
bm = bmesh.new()
for x in range(-146, -94, 6):
    bm_caixa(bm, x, x + 5.9, -112, -24, Z0, Z0 + 0.01, 0)
objeto("Patio_Piso", bm, mat("piso_bege"), c_pa, raiz_p)
# muro do pátio (2,4 m) no lado da rua (oeste e sul), com painéis de grade coloridos e portão de veículos
bm = bmesh.new()
bm_caixa(bm, -150, -149.6, -116, -20, Z0, Z0 + 2.4, 0)
bm_caixa(bm, -150, -92, -116, -115.6, Z0, Z0 + 0.6, 0)
bm_caixa(bm, -150, -92, -20.4, -20, Z0, Z0 + 2.4, 0)
objeto("Patio_Muro", bm, mat("concreto"), c_pa, raiz_p)
# painéis de grade (amarelo/azul/laranja) sobre a mureta sul, 2,5 m cada, portão de 8 m no meio
bm = bmesh.new(); mats = [mat("mural_amarelo"), mat("grade_azul"), mat("mural_laranja"), mat("ferro")]
x = -150.0; i = 0
while x < -92.5:
    x1 = min(x + 2.5, -92.0)
    if not (-128 < x < -120):
        bm_caixa(bm, x + 0.05, x1 - 0.05, -115.95, -115.65, Z0 + 0.6, Z0 + 2.4, i % 3)
        bm_caixa(bm, x1 - 0.06, x1 + 0.06, -116.0, -115.6, Z0, Z0 + 2.5, 3)
    i += 1; x = x1
for xx in [(-128 + 0.1 * j) for j in range(80)]:
    bm_caixa(bm, xx - 0.02, xx + 0.02, -115.85, -115.75, Z0, Z0 + 2.3, 3)
objeto("Patio_Grades_Portao", bm, mats, c_pa, raiz_p)
# galpões: A (frente esq., telha cinza), B e C (fundo, telha laranja geminados), D (lado da arena, telha cinza)
galpao("Patio_Galpao_A", c_pa, -146, -130, -110, -98, 3.4, "parede_amarela", "telha_cinza", raiz_p, aberto="n", semente=1)
galpao("Patio_Galpao_B", c_pa, -146, -130, -42, -28, 3.6, "parede_amarela", "telha_laranja", raiz_p, aberto="s", semente=2)
galpao("Patio_Galpao_C", c_pa, -128, -112, -42, -28, 3.6, "parede_laranja", "telha_laranja", raiz_p, aberto="s", semente=3)
galpao("Patio_Galpao_E", c_pa, -84, -60, -112, -101, 3.6, "parede_amarela", "telha_cinza", raiz_p, aberto="n", semente=5)
galpao("Patio_Galpao_D", c_pa, -112, -97, -100, -76, 3.6, "parede_amarela", "telha_cinza", raiz_p, aberto="o", semente=4)
# caixas de material soltas no pátio (reparo / equipamento)
bm = bmesh.new(); rnd = random.Random(9)
for i in range(14):
    cx, cy = rnd.uniform(-140, -118), rnd.uniform(-75, -50)
    s = rnd.uniform(0.6, 1.0); bm_caixa(bm, cx - s / 2, cx + s / 2, cy - s / 2, cy + s / 2, Z0, Z0 + s * 0.8, 0)
objeto("Patio_Caixas", bm, mat("caixa"), c_pa, raiz_p)
# saída própria das equipes até a plataforma: escada encostada no muro (sobe para o norte) com patamar de chegada
pe = (-93.6, -64.0)
escada("Patio_Escada_Plataforma", c_pa, pe, (0, 1), 2.4, Z0, PLAT, raiz_p, muretas=False, guarda_lados=("esq",))
bm = bmesh.new(); comp = round((PLAT - Z0) / ESP) * PISO
bm_caixa(bm, -94.8, -89.0, -64.0 + comp, -64.0 + comp + 2.4, Z0, PLAT, 0)
objeto("Patio_Escada_Plataforma_patamar", bm, mat("concreto"), c_pa, raiz_p)
guarda("Patio_Escada_Plataforma_guarda_patamar", c_pa, [(-94.8, -64.0 + comp, PLAT), (-94.8, -64.0 + comp + 2.4, PLAT), (-91.2, -64.0 + comp + 2.4, PLAT)], raiz_p, altura=1.05)

# ================================================================ blocos de apoio (x 92..165, y −125..−20)
raiz_a = empty("Apoio", (121, -68, Z0), c_ap)
bm = bmesh.new()
for x in range(94, 146, 6):
    bm_caixa(bm, x, x + 5.9, -112, -22, Z0, Z0 + 0.01, 0)
objeto("Apoio_Piso", bm, mat("piso_claro"), c_ap, raiz_a)
predio("Apoio_PrimeirosSocorros", c_ap, 106, 126, -110, -92, 2, "mural_laranja", raiz_a, frente="o", semente=1)
predio("Apoio_Lanchonete_Sanitarios", c_ap, 112, 140, -84, -62, 2, "mural_amarelo", raiz_a, frente="o", semente=2)
predio("Apoio_Manutencao_Deposito", c_ap, 132, 147, -110, -90, 1, "mural_azul", raiz_a, frente="o", semente=3)
predio("Apoio_Bilheteria", c_ap, 60, 84, -114, -101, 1, "mural_laranja", raiz_a, frente="o", semente=5)
predio("Apoio_Servicos", c_ap, 116, 146, -52, -26, 2, "mural_verde", raiz_a, frente="o", semente=4)
# escada de apoio até a plataforma, igual à do pátio (espelhada)
pe = (93.6, -64.0)
escada("Apoio_Escada_Plataforma", c_ap, pe, (0, 1), 2.4, Z0, PLAT, raiz_a, muretas=False, guarda_lados=("dir",))
bm = bmesh.new()
bm_caixa(bm, 89.0, 94.8, -64.0 + comp, -64.0 + comp + 2.4, Z0, PLAT, 0)
objeto("Apoio_Escada_Plataforma_patamar", bm, mat("concreto"), c_ap, raiz_a)
guarda("Apoio_Escada_Plataforma_guarda_patamar", c_ap, [(94.8, -64.0 + comp, PLAT), (94.8, -64.0 + comp + 2.4, PLAT), (91.2, -64.0 + comp + 2.4, PLAT)], raiz_a, altura=1.05)
# portão de serviço (acesso separado) no lado leste
bm = bmesh.new()
bm_caixa(bm, 149.6, 150, -116, -20, Z0, Z0 + 2.4, 0)
objeto("Apoio_Muro_Servico", bm, mat("concreto"), c_ap, raiz_a)

L.enquadrar((0, -70, 0), 200, 62, 0)
print("fase 4 ok")
