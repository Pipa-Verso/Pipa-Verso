# FASE 3 — plataformas de duelo (frente e fundo do gramado), fachada dos portões com torres de mural e pérgolas,
# escadarias largas da praça até o terraço da arena (+3 m) com canteiros entre os lances, rampas laterais (1:12),
# e terraços de grama em degraus no fundo (norte). Degraus 0,27 × 0,1875 (LEI).
import bpy, bmesh, sys, importlib, math
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
import arena_lib as L; importlib.reload(L)
import arena_arco as AR; importlib.reload(AR)
from arena_lib import *
from arena_arco import *

apagar(colecoes=("02_Plataformas", "03_Entrada", "04_Fundo"))
c_pl = colecao("02_Plataformas"); c_en = colecao("03_Entrada"); c_fu = colecao("04_Fundo")
ZG = PLAT + 0.02   # nível do gramado


# ================================================================ plataformas de duelo
def octogono(cx, cy, r, z0, z1, bm, mi=0, rot=22.5):
    poly = [(cx + r * math.cos(math.radians(rot + 45 * k)), cy + r * math.sin(math.radians(rot + 45 * k))) for k in range(8)]
    bm_prisma(bm, poly, z0, z1, mi)
    return poly


def plataforma(nome, cx, cy, frente, r, nivel):
    """octógono de raio r com nível 'nivel' degraus acima do gramado; frente = direção (dx, dy) da escada principal"""
    raiz = empty(nome, (cx, cy, ZG), c_pl)
    H = nivel * ESP; zt = ZG + H
    bm = bmesh.new()
    poly = octogono(cx, cy, r, ZG - 0.1, zt, bm, 0)
    objeto(nome + "_Corpo", bm, mat("concreto"), c_pl, raiz)
    # tampo: piso bege com octógonos laranja concêntricos (marcação de lançamento)
    bm = bmesh.new()
    octogono(cx, cy, r - 0.05, zt, zt + 0.01, bm, 0)
    objeto(nome + "_Piso", bm, mat("piso_bege"), c_pl, raiz)
    bm = bmesh.new()
    for rr in (r * 0.75, r * 0.45):
        a = [(cx + rr * math.cos(math.radians(22.5 + 45 * k)), cy + rr * math.sin(math.radians(22.5 + 45 * k))) for k in range(9)]
        b = [(cx + (rr - 0.5) * math.cos(math.radians(22.5 + 45 * k)), cy + (rr - 0.5) * math.sin(math.radians(22.5 + 45 * k))) for k in range(9)]
        bm_faixa(bm, a, b, zt + 0.014, 0)
    octogono(cx, cy, r * 0.15, zt + 0.01, zt + 0.016, bm, 0)
    objeto(nome + "_Marcas", bm, mat("piso_laranja"), c_pl, raiz)
    # murais coloridos nas faces externas
    for k in range(8):
        a0 = math.radians(22.5 + 45 * k); a1 = math.radians(22.5 + 45 * (k + 1))
        p0 = (cx + r * math.cos(a1), cy + r * math.sin(a1)); p1 = (cx + r * math.cos(a0), cy + r * math.sin(a0))
        mural(nome + f"_Mural_{k}", c_pl, p0, p1, ZG + 0.05, zt - 0.3, raiz, esp=0.03, semente=k + int(cx))
    # casinhas/torres de canto (guarita + depósito de equipamento) em dois cantos de trás
    d = Vector(frente).normalized(); f = Vector((-d.y, d.x))
    bm = bmesh.new()
    # guaritas nos dois cantos de trás, INTEIRAS dentro do octógono (cantos ≤ apótema − 1,2 m: sobra passagem até o guarda-corpo)
    lado = 3.0; ap = r * math.cos(math.radians(22.5))
    for sinal in (-1, 1):
        k = 1.0
        while True:
            c = Vector((cx, cy)) - d * (r * 0.42 * k) + f * (sinal * r * 0.38 * k)
            cantos = [c + d * (a * 1.8) + f * (b * 1.8) for a in (-1, 1) for b in (-1, 1)]   # inclui a laje de 3,6
            ok = all(max(abs((p - Vector((cx, cy))).dot(Vector((math.cos(math.radians(45 * j)), math.sin(math.radians(45 * j)))))) for j in range(8)) <= ap - 1.2 for p in cantos)
            if ok or k < 0.3: break
            k -= 0.05
        bm_caixa_girada(bm, c.x, c.y, math.degrees(math.atan2(d.y, d.x)), lado, lado, zt, zt + 2.6, 0)
        bm_caixa_girada(bm, c.x, c.y, math.degrees(math.atan2(d.y, d.x)), lado + 0.6, lado + 0.6, zt + 2.6, zt + 2.85, 1)
        print(nome, "guarita", "dentro" if ok else "AJUSTAR", "a", round((c - Vector((cx, cy))).length, 2), "m do centro")
    objeto(nome + "_Guaritas", bm, [mat("mural_azul"), mat("concreto")], c_pl, raiz)
    # escada principal larga (4 m) na frente, e duas escadas laterais (1,6 m) — 0,27 × 0,1875
    comp = nivel * PISO
    pe = Vector((cx, cy)) + d * (r * 0.924 + comp)
    escada(nome + "_Escada_frente", c_pl, pe, -d, 4.0, ZG, zt, raiz, muretas=True)
    for sinal in (-1, 1):
        lado = f * sinal
        pe2 = Vector((cx, cy)) + lado * (r * 0.924 + comp) + d * (r * 0.2)
        escada(nome + f"_Escada_lado_{'a' if sinal > 0 else 'b'}", c_pl, pe2, -lado, 1.6, ZG, zt, raiz, muretas=False, guarda_lados=("esq", "dir"))
    # guarda-corpo na borda (abre nas escadas): segmentos do octógono menos os que recebem escada
    for k in range(8):
        a0 = math.radians(22.5 + 45 * k); a1 = math.radians(22.5 + 45 * (k + 1))
        p0 = Vector((cx + (r - 0.08) * math.cos(a0), cy + (r - 0.08) * math.sin(a0)))
        p1 = Vector((cx + (r - 0.08) * math.cos(a1), cy + (r - 0.08) * math.sin(a1)))
        meio = ((p0 + p1) / 2 - Vector((cx, cy))).normalized()
        abre = max(meio.dot(d), meio.dot(f), meio.dot(-f)) > 0.95
        if abre:
            # deixa o vão central da escada: guarda só nas pontas
            larg_vao = 4.4 if meio.dot(d) > 0.95 else 2.0
            Lseg = (p1 - p0).length; t = (p1 - p0).normalized(); m = (p0 + p1) / 2
            for a_, b_ in ((p0, m - t * larg_vao / 2), (m + t * larg_vao / 2, p1)):
                if (b_ - a_).length > 0.3:
                    guarda(nome + f"_Guarda_{k}_{'a' if a_ is p0 else 'b'}", c_pl, [(*a_, zt), (*b_, zt)], raiz, altura=1.05)
        else:
            guarda(nome + f"_Guarda_{k}", c_pl, [(*p0, zt), (*p1, zt)], raiz, altura=1.05)
    raiz["nivel_m"] = round(H, 4); raiz["raio"] = r
    print(nome, "altura", round(H, 3), "m", nivel, "degraus")


# frente (sul): mais baixa (8 degraus = 1,5 m), raio 11; fundo (norte): mais alta (16 degraus = 3,0 m), raio 9
plataforma("Plataforma_Frente", 0, -CAMPO_B + 14, (0, 1), 11.0, 8)     # escada principal virada para o norte (para a outra plataforma)
plataforma("Plataforma_Fundo", 0, CAMPO_B - 11, (0, -1), 9.0, 16)       # escada principal virada para o sul (de frente para a da Frente)


# ================================================================ entrada cívica (sul)
# terraço dos portões: a plataforma termina em y = −95; a fachada fica sobre a borda (y −95 .. −99)
raiz_e = empty("Entrada_Civica", (0, -97, PLAT), c_en)
Y_FACH = -95.0
bm = bmesh.new()
# laje do terraço avançado (y −95 .. −103), largura ±40, no nível PLAT, para os portões e a chegada das escadas
bm_caixa(bm, -41, 41, -103, -95, CALC_Z, PLAT, 0)
objeto("Entrada_Terraco", bm, mat("piso_bege"), c_en, raiz_e)
# fachada: 4 vãos de portão (8 m) entre 5 pilares de concreto (2,2 m), altura 6,5 m; 2 torres de mural (3 × 3 × 13 m) nas pontas
vaos = [(-34, -18), (-16, 0), (0, 16), (18, 34)]
pilares = [(-36.2, -34), (-18, -16), (-1.1, 1.1), (16, 18), (34, 36.2)]
bm = bmesh.new()
for x0, x1 in pilares:
    bm_caixa(bm, x0, x1, -97.4, -95.2, PLAT, PLAT + 6.8, 0)
    bm_caixa(bm, x0 - 0.15, x1 + 0.15, -97.6, -95.0, PLAT + 6.8, PLAT + 7.1, 0)
# viga superior contínua sobre os portões
bm_caixa(bm, -36.2, 36.2, -97.0, -95.4, PLAT + 5.2, PLAT + 6.0, 0)
objeto("Entrada_Pilares", bm, mat("concreto"), c_en, raiz_e)
# grades de portão (catracas): barras verticais a cada 0,15 m, 2,6 m de altura, com folga central de 3 m aberta (portão aberto)
bm = bmesh.new()
for x0, x1 in vaos:
    xm = (x0 + x1) / 2
    x = x0 + 0.1
    while x < x1 - 0.1:
        if abs(x - xm) > 1.6:
            bm_caixa(bm, x - 0.025, x + 0.025, -96.35, -96.25, PLAT, PLAT + 2.6, 0)
        x += 0.15
    bm_caixa(bm, x0, xm - 1.6, -96.4, -96.2, PLAT + 2.55, PLAT + 2.7, 0)
    bm_caixa(bm, xm + 1.6, x1, -96.4, -96.2, PLAT + 2.55, PLAT + 2.7, 0)
    # catracas (3 por vão) na folga central — postes baixos de 1 m
    for dx in (-1.0, 0.0, 1.0):
        bm_caixa(bm, xm + dx - 0.12, xm + dx + 0.12, -96.6, -96.0, PLAT, PLAT + 1.0, 0)
objeto("Entrada_Grades", bm, mat("ferro"), c_en, raiz_e)
# pérgolas de madeira sobre cada vão (marquise curta, 4 m de profundidade para fora)
for i, (x0, x1) in enumerate(vaos):
    pergola(f"Entrada_Pergola_{i}", c_en, (x0 + 0.2, -97.5), (x1 - 0.2, -97.5), 4.0, PLAT, raiz_e, altura=5.0, passo_ripa=0.35)
# torres de mural
for k, x in enumerate((-38.6, 38.6)):
    bm = bmesh.new(); bm_caixa(bm, x - 1.6, x + 1.6, -102.6, -99.4, PLAT, PLAT + 13.0, 0)
    objeto(f"Entrada_Torre_{k}", bm, mat("concreto"), c_en, raiz_e)
    for lado, (p0, p1) in enumerate((((x - 1.6, -102.6), (x + 1.6, -102.6)), ((x + 1.6, -99.4), (x - 1.6, -99.4)),
                                     ((x - 1.6, -99.4), (x - 1.6, -102.6)), ((x + 1.6, -102.6), (x + 1.6, -99.4)))):
        mural(f"Entrada_Torre_{k}_Mural_{lado}", c_en, p1, p0, PLAT + 0.5, PLAT + 12.5, raiz_e, esp=0.04, semente=40 + k * 4 + lado)
    # escada de agarrar na face norte da torre (voltada para o terraço), rente ao topo de 13 m
    escada_agarrar(f"Entrada_Torre_{k}_EscadaAgarrar", c_en, x, -99.4 + 0.04, 0.0, 1.0, PLAT, PLAT + 13.0, raiz_e)

# escadarias da praça (CALC_Z) até o terraço (PLAT): 16 degraus × 0,27 = 4,32 m; 3 lances largos com canteiros entre eles
H = PLAT - CALC_Z
lances = [(-26.0, 12.0), (0.0, 12.0), (26.0, 12.0)]   # (centro x, largura)
comp = round(H / ESP) * PISO
for i, (xc, w) in enumerate(lances):
    pe = (xc, -103 - comp)
    escada(f"Entrada_Escadaria_{i}", c_en, pe, (0, 1), w, CALC_Z, PLAT, raiz_e, muretas=True, guarda_lados=())
    # corrimãos intermediários a cada ~4 m (acessibilidade)
    for xx in (xc - w / 6, xc + w / 6):
        guarda(f"Entrada_Escadaria_{i}_corrimao_{'a' if xx < xc else 'b'}", c_en,
               [(xx, -103 - comp, CALC_Z + ESP + 0.92), (xx, -103, PLAT + 0.92)], raiz_e, altura=0.92, pontos_z=True)
# canteiros elevados entre os lances (com palmeira), descem junto da escada
for i, xc in enumerate((-13.0, 13.0)):
    canteiro(f"Entrada_Canteiro_meio_{i}", c_en, xc - 6.4 + 0.25, xc + 6.4 - 0.25, -103 - comp, -103, CALC_Z, raiz_e, alt=PLAT - CALC_Z - 0.6, semente=i)
# rampas laterais (1:12, 1,8 m de largura) com patamares a cada 9 m de comprimento (0,75 m de subida), em zigue-zague
def rampa(nome, x_pe, y0, sentido_x, larg=1.8):
    """rampa reta solta na praça (faixa y0..y0+larg), lances 1:12 de 0,75 m com patamares de 1,8 m,
    subindo de CALC_Z a PLAT no sentido sentido_x; chega na lateral do terraço dos portões. Guarda dos dois lados."""
    z = CALC_Z; x = x_pe; s = sentido_x; k = 0
    bm = bmesh.new(); pts = [(x, z)]
    while z < PLAT - 1e-3:
        dz = min(0.75, PLAT - z); L_ = dz * 12; x1 = x + s * L_
        vs = [bm.verts.new(v) for v in ((x, y0, CALC_Z - 0.05), (x1, y0, CALC_Z - 0.05), (x1, y0 + larg, CALC_Z - 0.05), (x, y0 + larg, CALC_Z - 0.05),
                                         (x, y0, z), (x1, y0, z + dz), (x1, y0 + larg, z + dz), (x, y0 + larg, z))]
        for q in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            bm.faces.new([vs[i] for i in q])
        z += dz; pts.append((x1, z))
        x2 = x1 + s * 1.8
        xa, xb = sorted((x1, x2)); bm_caixa(bm, xa, xb, y0, y0 + larg, CALC_Z - 0.05, z, 0)
        pts.append((x2, z)); x = x2; k += 1
    objeto(nome, bm, mat("concreto"), c_en, raiz_e)
    for lado, yy in (("s", y0 + 0.05), ("n", y0 + larg - 0.05)):
        guarda(nome + "_Guarda_" + lado, c_en, [(px, yy, pz + 0.92) for px, pz in pts], raiz_e, altura=0.92, pontos_z=True)
    return k, x


nl, xf = rampa("Entrada_Rampa_O", -84.2, -98.8, +1)
nl2, xf2 = rampa("Entrada_Rampa_L", 84.2, -98.8, -1)
print("rampas: lances", nl, nl2, "terminam em x", round(xf, 2), round(xf2, 2))

# escadas do portão norte: da calçada do fundo até a plataforma (paralelas à borda), com laje de ligação
raiz_n = empty("Entrada_Norte", (0, 99, PLAT), c_en)
for sinal in (-1, 1):
    escada("Entrada_Norte_Escada_" + ("O" if sinal < 0 else "L"), c_en, (sinal * 12.6, 98.0 + 1.2), (-sinal, 0), 2.4, CALC_Z, PLAT, raiz_n, muretas=False, guarda_lados=("esq", "dir"))
bm = bmesh.new(); bm_caixa(bm, -8.25, 8.25, 96.5, 100.4, CALC_Z, PLAT, 0)
objeto("Entrada_Norte_Laje", bm, mat("piso_bege"), c_en, raiz_n)
guarda("Entrada_Norte_Guarda", c_en, [(-8.25, 100.35, PLAT), (8.25, 100.35, PLAT)], raiz_n, altura=1.05)

# ================================================================ fundo (norte): terraços de grama em degraus atrás da plataforma do fundo
raiz_f = empty("Fundo_Terracos", (0, CAMPO_B + 10, PLAT), c_fu)
bm = bmesh.new(); bm_g = bmesh.new()
for ga, gb in ((81, 87.5), (92.5, 99)):
    for k in range(4):
        off0 = 10.0 + k * 3.0; off1 = 28.0 if k == 3 else off0 + 3.0; z = PLAT + (k + 1) * 0.75
        loft_arco(bm, CAMPO_A, CAMPO_B, ga, gb, 10, [(off0, PLAT), (28.0, PLAT), (28.0, z), (off0, z)], 0)
        loft_arco(bm_g, CAMPO_A, CAMPO_B, ga + 0.3, gb - 0.3, 10, [(off0 + 0.4, z), (off1 - 0.2, z), (off1 - 0.2, z + 0.06), (off0 + 0.4, z + 0.06)], 0)
objeto("Fundo_Terracos_Corpo", bm, mat("concreto"), c_fu, raiz_f)
objeto("Fundo_Terracos_Grama", bm_g, mat("grama"), c_fu, raiz_f)
# escadaria central dos terraços (4 × 4 espelhos)
pe = ponto_arco(CAMPO_A, CAMPO_B, 90, 10.0) - Vector((0, 0.0))
escada("Fundo_Escadaria", c_fu, pe, (0, 1), 5.0, PLAT, PLAT + 3.0, raiz_f, muretas=True)
# pavilhão do fundo (portão norte) com pérgola e torres de mural
bm = bmesh.new()
for x0, x1 in ((-14, -11), (11, 14)):
    bm_caixa(bm, x0, x1, 79, 82, PLAT + 3.0, PLAT + 9.5, 0)
objeto("Fundo_Pavilhao_Pilares", bm, mat("concreto"), c_fu, raiz_f)
pergola("Fundo_Pavilhao_Pergola", c_fu, (-13, 80.5), (13, 80.5), 5.0, PLAT + 3.0, raiz_f, altura=4.5)
for k, x in enumerate((-12.5, 12.5)):
    mural(f"Fundo_Pavilhao_Mural_{k}", c_fu, (x + 1.5, 79), (x - 1.5, 79), PLAT + 3.3, PLAT + 9.3, raiz_f, esp=0.04, semente=70 + k)

L.enquadrar((0, -60, 0), 190, 58, 0)
