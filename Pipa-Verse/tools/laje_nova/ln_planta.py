# Laje Nova — planta técnica digitalizada da vista superior aprovada (pixels de 1536x1024; 0,15 m/px).
# Norte = topo da imagem (+Y no Blender). Cotas: baixo 0 m, médio 6 m, alto 12 m, laje principal 15 m, telhados do circuito 18 m.
# Medidas de interação vindas do 02_correcoes_0310 / Jogador.cs: degrau 0,1875 x 0,27; lance de 16 degraus = 3 m;
# patamar 1,5 m; escalada até 2,4 m (muros sem guarda-corpo > 2,4 m); guarda-corpo 1,1 m; pé-direito 3 m.

Z_BAIXO, Z_MEDIO, Z_ALTO, Z_LAJE, Z_CIRCUITO = 0.0, 6.0, 12.0, 15.0, 18.0
ESPELHO, PISO, DEGRAUS_LANCE, PATAMAR = 0.1875, 0.27, 16, 1.5
PE_DIREITO, GUARDA = 3.0, 1.1

# Contornos (topo dos muros de contenção)
NIVEL_MEDIO = [(0,240),(100,245),(150,260),(190,290),(560,288),(620,282),(1000,285),(1400,282),(1450,260),(1470,190),(1536,170),
               (1536,610),(1480,605),(1100,608),(700,590),(470,565),(463,482),(413,500),(330,520),(315,481),(238,508),(162,536),(105,594),(95,600),(0,600)]
GUARDA_MEDIO = [11, 12, 13, 14, 15, 16, 17, 19, 20, 21, 22, 23]   # arestas com queda (a 18 cruza a rua no início da descida)
NIVEL_ALTO = [(0,-260),(1536,-260),(1536,170),(1470,190),(1450,260),(1400,282),(1000,285),(620,282),(560,288),(190,290),(150,260),(100,245),(0,240)]
import json as _json, os as _os
_RB = _os.path.join(_os.path.dirname(_os.path.abspath(__file__)), "ln_rebaixo.json")
NIVEL_ALTO_REBAIXO_M = _json.load(open(_RB))["NIVEL_ALTO_REBAIXO_M"] if _os.path.exists(_RB) else None   # metros, já sem a faixa da rampa
LAJE = [(105,95),(130,55),(170,40),(400,30),(480,45),(500,70),(498,170),(440,195),(330,210),(250,192),(190,170),(130,140)]

# Ruas: (nome, pontos px, largura m, calçada m, perfil de cota [(índice, cota)...] interpolado por comprimento, pontas sem saída)
# Rua_Media continua como descida até a rua baixa (6 m até o ponto 8, 0 m no ponto 13: ~8,7 %).
RUAS = [
    ("Rua_Alta", [(505,240),(800,240),(1100,240),(1350,240),(1410,237),(1446,216),(1464,180),(1475,120),(1480,20)], 7.5, 2.5, [(0, Z_ALTO)], ("ini",)),
    ("Rua_Media", [(888,421),(820,411),(760,402),(700,421),(620,432),(540,435),(470,441),(400,468),(330,512),(250,541),(180,566),
                   (135,612),(115,680),(108,760),(106,840),(110,910)], 6.5, 2.0, [(0, Z_MEDIO), (8, Z_MEDIO), (13, Z_BAIXO), (15, Z_BAIXO)], ("ini",)),
    ("Rua_Baixa", [(-80,910),(400,910),(800,910),(1200,910),(1620,910)], 7.5, 2.5, [(0, Z_BAIXO)], ()),
    ("Rua_Viela", [(1075,688),(1075,800),(1075,910)], 5.0, 1.5, [(0, Z_BAIXO)], ("ini",)),
    ("Rua_Direita", [(1495,622),(1500,760),(1500,910)], 5.5, 1.5, [(0, Z_BAIXO)], ("ini",)),
]

# Rampa em S: sai da rua alta como bifurcação (pista sul), desce rente ao muro, faz o U e entronca na rua média.
# 06/10: o fim da rampa virava para LESTE e entrava na rua média de frente (conversão de ~135° para quem segue para oeste,
# impossível para carro). Agora, do fundo do U, ela já curva para OESTE e se junta à rua média como alça (raio ~9 m).
RAMPA = [(1120,242),(1070,249),(1015,266),(960,288),(900,304),(820,309),(765,313),(732,329),(716,353),(712,385),(694,408),(668,422),(630,432)]
# 05/10 (Eduardo: "elevação que atrapalha qualquer carro"): a rampa descia ainda colada na rua alta (a partir de 7,6 m),
# e a emenda virava um degrau diagonal de até 40 cm. Agora fica na cota da rua alta até quase se separar dela
# (ponto 2,7 = 22 m; na separação, 25 m, desceu só 10 cm) e desce em rampa linear com concordância nas pontas,
# chegando à rua média no ponto 8, antes da curva em U (dobra da borda interna 7 cm; inclinação máx. ~17 %).
RAMPA_PERFIL = [(0, Z_ALTO), (2.7, Z_ALTO), (8, Z_MEDIO), (10, Z_MEDIO)]
RAMPA_LARG = 6.0

# Escadas públicas: (nome, topo px, direção de descida (dx,dy) px, largura m, cota base, cota topo)
ESCADAS = [
    ("Escadaria_Central", (590,288), (0,1), 6.0, Z_MEDIO, Z_ALTO),
    ("Escadaria_Praca", (665,588), (0,1), 5.0, Z_BAIXO, Z_MEDIO),
    ("Escadaria_Leste", (1068,607), (0,1), 5.0, Z_BAIXO, Z_MEDIO),
    ("Escadaria_Oeste", (178,280), (0,1), 3.5, Z_MEDIO, Z_ALTO),
    ("Escada_Laje", (466,186), (0,1), 3.0, Z_ALTO, Z_LAJE),
    ("Escada_Circuito_A", (790,122), (0,1), 3.0, Z_ALTO, Z_CIRCUITO),
    ("Escada_Circuito_B", (992,122), (0,1), 3.0, Z_ALTO, Z_CIRCUITO),
    ("Escada_Laje_Ponte", (497,105), (-1,0), 3.0, Z_LAJE, Z_CIRCUITO),
]
# Pontes curtas do circuito de telhados: (nome, p0, p1, largura m, cota)
PONTES = [
    ("Ponte_Laje_B1", (497,105), (582,105), 3.0, Z_CIRCUITO),
    ("Ponte_B2_B3", (743,112), (837,112), 3.0, Z_CIRCUITO),
    ("Ponte_B5_B6", (1083,120), (1167,120), 3.0, Z_CIRCUITO),
    ("Passarela_B4_B5", (985,122), (1022,122), 3.0, Z_CIRCUITO),
]

# Prédios: (nome, x0,y0,x1,y1 px, cota base, andares, cor, frente N/S/L/O, extras)
# extras: c=caixa d'água, a=telhado acessível (circuito), t=piso de terracota, l=loja térrea com toldo, s=placas solares, r=tanque vermelho
PREDIOS = [
    ("B1", 580,62,645,210, Z_ALTO, 2, "6fa8c8", "S", "ca"),
    ("B2", 645,85,745,210, Z_ALTO, 2, "e8b443", "S", "at"),
    ("B3", 835,75,905,210, Z_ALTO, 2, "3d6fd1", "S", "a"),
    ("B4", 905,75,965,210, Z_ALTO, 3, "f0c040", "S", "c"),
    ("B5", 1020,90,1085,210, Z_ALTO, 2, "e8b443", "S", "a"),
    ("B6", 1165,50,1285,215, Z_ALTO, 2, "8fc06a", "S", "ca"),
    ("B7", 1285,70,1385,230, Z_ALTO, 3, "e9a948", "S", "tl"),
    ("B8", 1385,100,1418,222, Z_ALTO, 3, "d2553a", "S", ""),
    ("M1", 155,395,262,520, Z_MEDIO, 2, "d2553a", "S", "c"),
    ("M2", 262,400,350,465, Z_MEDIO, 2, "e3d6bd", "S", ""),
    ("M3", 300,465,360,505, Z_MEDIO, 1, "f0c040", "S", "l"),
    ("M4", 345,330,415,450, Z_MEDIO, 3, "8fc06a", "S", "ct"),
    ("Loja_Materiais", 520,448,655,555, Z_MEDIO, 2, "b9d8c2", "N", "ls"),
    ("M6", 700,438,742,510, Z_MEDIO, 3, "f0c040", "O", ""),
    ("M7", 700,510,782,565, Z_MEDIO, 1, "d2553a", "S", ""),
    ("M8", 825,440,880,570, Z_MEDIO, 2, "8fc06a", "O", ""),
    ("M9", 905,515,1015,595, Z_MEDIO, 2, "e7a0b0", "N", "t"),
    ("M10", 1015,520,1092,595, Z_MEDIO, 2, "e8b443", "N", ""),
    ("Venda_Refrescos", 980,345,1050,398, Z_MEDIO, 1, "e9853a", "S", "l"),
    ("M12", 1050,318,1135,440, Z_MEDIO, 3, "f0c040", "S", "c"),
    ("M13", 1135,330,1240,470, Z_MEDIO, 3, "e3d6bd", "O", ""),
    ("M14", 1140,470,1220,560, Z_MEDIO, 2, "e9853a", "S", "tl"),
    ("M15", 1245,305,1330,460, Z_MEDIO, 3, "e3d6bd", "S", ""),
    ("M16", 1330,320,1400,398, Z_MEDIO, 2, "5b7fd6", "S", "r"),
    ("M17", 1330,398,1420,455, Z_MEDIO, 2, "f0c040", "S", ""),
    ("M18", 1290,458,1400,580, Z_MEDIO, 3, "e9853a", "S", "cl"),
    ("M19", 1420,415,1488,520, Z_MEDIO, 2, "e07a3a", "S", "t"),
    ("ML1", 40,270,135,340, Z_MEDIO, 2, "f0c040", "L", ""),
    ("ML2", 0,400,60,480, Z_MEDIO, 2, "e3d6bd", "L", ""),
    ("L1", 160,640,205,715, Z_BAIXO, 2, "e9853a", "O", "t"),
    ("L2", 205,600,300,700, Z_BAIXO, 2, "8fc06a", "S", ""),
    ("L3", 185,700,300,860, Z_BAIXO, 2, "e3d6bd", "S", "sl"),
    ("L4", 320,592,415,700, Z_BAIXO, 3, "f0c040", "S", "c"),
    ("L5", 300,700,412,860, Z_BAIXO, 2, "e9853a", "S", "l"),
    ("L6", 415,630,500,795, Z_BAIXO, 2, "5b7fd6", "S", "c"),
    ("L7", 500,640,572,740, Z_BAIXO, 2, "e9853a", "S", ""),
    ("L8", 500,740,572,860, Z_BAIXO, 2, "d2553a", "S", "l"),
    ("L9", 572,625,618,720, Z_BAIXO, 3, "8fc06a", "S", "c"),
    ("L10", 425,795,500,860, Z_BAIXO, 1, "f0c040", "S", ""),
    ("Quiosque_Praca", 690,655,725,700, Z_BAIXO, 1, "f0c040", "S", "l"),
    ("P2", 725,645,800,697, Z_BAIXO, 2, "6fa8c8", "S", "t"),
    ("L11", 910,660,988,860, Z_BAIXO, 3, "f0c040", "S", "c"),
    ("L12", 988,665,1045,860, Z_BAIXO, 2, "e9853a", "S", "l"),
    ("L13", 1108,645,1140,760, Z_BAIXO, 2, "f0c040", "O", ""),
    ("L14", 1140,640,1200,770, Z_BAIXO, 3, "8fc06a", "S", "c"),
    ("L15", 1112,760,1195,860, Z_BAIXO, 1, "d2553a", "S", "tl"),
    ("L16", 1195,745,1315,860, Z_BAIXO, 2, "f0c040", "S", "cl"),
    ("L17", 1200,680,1262,745, Z_BAIXO, 2, "e3d6bd", "S", ""),
    ("L18", 1262,670,1320,745, Z_BAIXO, 2, "e9853a", "S", "t"),
    ("L19", 1345,675,1440,860, Z_BAIXO, 3, "e9853a", "S", "c"),
    ("L20", 1440,700,1468,775, Z_BAIXO, 2, "e7a0b0", "S", ""),
    ("LE1", 0,680,72,760, Z_BAIXO, 2, "f0c040", "L", ""),
    ("LE2", 0,770,72,862, Z_BAIXO, 2, "e9853a", "L", "c"),
    ("LD1", 1525,620,1600,700, Z_BAIXO, 2, "5b7fd6", "O", ""),
    ("LD2", 1525,740,1600,862, Z_BAIXO, 2, "f0c040", "O", "c"),
    ("S1", 85,945,160,1040, Z_BAIXO, 2, "e9853a", "N", "t"),
    ("S2", 180,955,250,1040, Z_BAIXO, 2, "e3d6bd", "N", ""),
    ("S3", 300,955,365,1040, Z_BAIXO, 1, "f0c040", "N", ""),
    ("S4", 460,955,590,1040, Z_BAIXO, 2, "e3d6bd", "N", "c"),
    ("S5", 660,968,750,1040, Z_BAIXO, 2, "e7a0b0", "N", ""),
    ("S6", 760,968,830,1040, Z_BAIXO, 2, "e3d6bd", "N", ""),
    ("S7", 870,945,940,1040, Z_BAIXO, 3, "e9853a", "N", ""),
    ("S8", 960,958,1100,1040, Z_BAIXO, 2, "5b7fd6", "N", "c"),
    ("S9", 1225,950,1310,1040, Z_BAIXO, 2, "e9853a", "N", "tc"),
    ("S10", 1320,968,1400,1040, Z_BAIXO, 2, "f0c040", "N", ""),
    ("S11", 1480,945,1560,1040, Z_BAIXO, 2, "5b7fd6", "N", ""),
]

PRACA = (665, 700, 885, 872)          # praça baixa de chegada (piso elevado 0,375 m = 2 degraus)
PRACA_CANTEIRO = ((755, 790), 33)     # canteiro circular com árvore
PATIO = [(880,400),(1095,400),(1095,515),(880,515)]   # pátio do festival, nível médio
ARVORES = [(662,252),(858,252),(930,248),(1005,255),(1230,268),(460,490),(440,372),(505,382),(595,372),(700,420),(790,345),
           (40,320),(30,560),(60,640),(40,790),(160,742),(150,805),(470,830),(632,770),(605,832),(870,780),(880,842),(1300,650),
           (1165,795),(755,775),(250,925),(380,938),(640,905),(1020,915),(1250,915),(1385,925),(1475,935),(55,940),(530,945),
           (1150,958),(1250,640),(1500,560),(1495,470),(1510,360),(1505,250),(1170,175),(1100,150),(440,140),(560,170)]


# ------------------------------------------------------------------ afastamento dos prédios (nunca invadem rua, calçada, escada, rampa, praça, pátio ou beira de patamar)
import math as _m

def _px_m(p): return ((p[0] - 768) * 0.15, (512 - p[1]) * 0.15)

def _amostrar(pts, passo=0.5):
    out = []
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]; L = _m.dist(a, b); n = max(1, int(L / passo))
        out += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
    out.append(pts[-1]); return out

def obstaculos():
    """grupos de obstáculos: [(nome, [(x, y, raio) ...])] em metros"""
    g = []
    for nome, px, larg, calc, perfil, pontas in RUAS:
        r = larg / 2 + calc + 0.3; pts = _amostrar([_px_m(p) for p in px])
        for i in range(0, len(pts), 40):                       # trechos de ~20 m (curvas mudam de lado)
            g.append((nome, [(x, y, r) for x, y in pts[i:i + 41]]))
    pts = _amostrar([_px_m(p) for p in RAMPA])
    for i in range(0, len(pts), 30): g.append(("Rampa", [(x, y, RAMPA_LARG / 2 + 0.6) for x, y in pts[i:i + 31]]))
    for nome, topo, dr, larg, zb, zt in ESCADAS:
        n = max(1, round((zt - zb) / 3.0)); comp = 1.5 + n * 16 * 0.27 + (n - 1) * 1.5
        t = _px_m(topo); d = (dr[0], -dr[1]); L = _m.hypot(*d); d = (d[0] / L, d[1] / L)
        g.append((nome, [(t[0] + d[0] * s, t[1] + d[1] * s, larg / 2 + 0.6) for s in [k * 0.5 for k in range(int(comp / 0.5) + 2)]]))
    for nome, rect in (("Praca", PRACA), ("Patio", (PATIO[0][0], PATIO[0][1], PATIO[2][0], PATIO[2][1]))):
        x0, y0, x1, y1 = rect
        g.append((nome, [(*_px_m((px, py)), 0.3) for px in range(x0, x1 + 1, 3) for py in range(y0, y1 + 1, 3)]))
    for nomep, poly in (("Medio", NIVEL_MEDIO), ("Alto", NIVEL_ALTO), ("Laje", LAJE)):
        m = [_px_m(p) for p in poly] + [_px_m(poly[0])]
        for i in range(len(m) - 1):
            g.append((f"{nomep}_aresta{i}", [(x, y, 0.9) for x, y in _amostrar([m[i], m[i + 1]], 0.4)]))
    return g

def _dentro(p, poly):
    x, y = p; ins = False
    for i in range(len(poly)):
        x1, y1 = poly[i - 1]; x2, y2 = poly[i]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1: ins = not ins
    return ins

def cota_planta(p):
    if _dentro(p, [_px_m(q) for q in NIVEL_ALTO]): return Z_ALTO
    if _dentro(p, [_px_m(q) for q in NIVEL_MEDIO]): return Z_MEDIO
    return Z_BAIXO

def _toca(R, o):
    dxo = max(R[0] - o[0], 0, o[0] - R[2]); dyo = max(R[1] - o[1], 0, o[1] - R[3])
    return dxo * dxo + dyo * dyo < o[2] * o[2] - 1e-6

def predios_ajustados(relatorio=None):
    """cada grupo de obstáculo (rua, escada, rampa, aresta de patamar...) recua UM lado do prédio: o voltado para o ponto mais próximo"""
    grupos = obstaculos(); out = []
    for p in PREDIOS:
        nome, x0, y0, x1, y1, zb = p[:6]
        a, b = _px_m((x0, y1)), _px_m((x1, y0)); R = [a[0], a[1], b[0], b[1]]; orig = list(R)
        for _ in range(12):
            mudou = False
            for gn, pts in grupos:
                hit = [o for o in pts if _toca(R, o)]
                if not hit: continue
                cx, cy = (R[0] + R[2]) / 2, (R[1] + R[3]) / 2; hw, hh = (R[2] - R[0]) / 2, (R[3] - R[1]) / 2
                # ponto do grupo mais perto do retângulo decide o lado
                o = min(hit, key=lambda o: max(R[0] - o[0], 0, o[0] - R[2]) ** 2 + max(R[1] - o[1], 0, o[1] - R[3]) ** 2 - o[2] ** 2)
                ux, uy = (o[0] - cx) / max(hw, 0.1), (o[1] - cy) / max(hh, 0.1)
                if abs(ux) >= abs(uy): lado = "L" if ux > 0 else "O"
                else: lado = "N" if uy > 0 else "S"
                for o in hit:
                    if lado in "LO":
                        dyo = max(R[1] - o[1], 0, o[1] - R[3]); k = (max(o[2] ** 2 - dyo ** 2, 0)) ** 0.5 + 0.02
                        if lado == "L": R[2] = min(R[2], o[0] - k)
                        else: R[0] = max(R[0], o[0] + k)
                    else:
                        dxo = max(R[0] - o[0], 0, o[0] - R[2]); k = (max(o[2] ** 2 - dxo ** 2, 0)) ** 0.5 + 0.02
                        if lado == "N": R[3] = min(R[3], o[1] - k)
                        else: R[1] = max(R[1], o[1] + k)
                mudou = True
            if not mudou or R[2] - R[0] < 3.5 or R[3] - R[1] < 3.5: break
        X0, Y0, X1, Y1 = R
        ok = X1 - X0 >= 3.5 and Y1 - Y0 >= 3.5 and cota_planta(((X0 + X1) / 2, (Y0 + Y1) / 2)) == zb
        corte = [round(abs(R[i] - orig[i]), 1) for i in range(4)]
        if relatorio is not None and (any(corte) or not ok):
            relatorio.append((nome, "corte O/S/L/N m", corte, round(X1 - X0, 1), round(Y1 - Y0, 1), "ok" if ok else "DESCARTADO"))
        if ok: out.append((nome, X0, Y0, X1, Y1) + tuple(p[5:]))
    return out
