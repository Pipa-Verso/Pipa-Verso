# PF_Shop_ReeloBikes — bicicletaria no estilo da Reelo Pipas aprovada (17/10/2026).
# Placa SIGN_ReeloBikes (guia de fachadas): moldura amarela com friso marinho e parafusos, painel verde com estrada,
# morros e nuvens em relevo, "REELO" creme e "BIKES" amarelo (maior massa) com contorno marinho, coroa da marca,
# plaquinha de madeira "Bicicletaria · Manobras", roda de BMX DE VERDADE saindo pela esquerda e coroa (catraca) +
# chave de boca à direita, suportes com recuo de 0,30 m.
# Fachada: parede verde-claro, marquise verde com corrente de elos, vitrine de vidro, paraciclo com 2 BMX e calibrador.
# Loja (lógica de bicicletaria): BMX penduradas pela roda na parede da esquerda + rack de rodas no chão; painel perfurado
# de peças na direita (guidões, selins, pedais, manoplas, coroas, pedivelas, pegs, correntes); bancada de oficina no
# canto do fundo à direita com cavalete e BMX em manutenção; caixa no fundo à esquerda; TV de MANOBRAS no fundo
# (as manobras se compram aqui); duas BMX de vitrine viradas para a rua.
import bpy, math, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas")
import rodas_lib as R; importlib.reload(R)
import casca as K; importlib.reload(K)
L = R.L
from mathutils import Vector

# variante por prédio (17/10/2026): SUFIXO "" = casas (aprovada); "_Centro" = térreo de 4,2 m (parede pintada até 4,35 m, placa de 2,75 a 5,25 m)
SUFIXO = globals().get("SUFIXO", ""); ALT_PAREDE = globals().get("ALT_PAREDE", 5.6); PLACA_Z = globals().get("PLACA_Z", 3.25)
NOME = "ReeloBikes" + SUFIXO; OX = 0.0 + (0.0 if not SUFIXO else 40.0)
M = {k: R.mat("MAT_ReeloBikes_" + k, v[0], *v[1:]) for k, v in {
    "Verde": ("#2fae4e", 0.7), "VerdeEsc": ("#1f7a3a", 0.7), "VerdeClaro": ("#8fd46b", 0.8), "Amarelo": ("#ffc93c", 0.7),
    "Creme": ("#fff3df", 0.75), "Marinho": ("#1d2b57", 0.7), "Branco": ("#ffffff", 0.8), "Asfalto": ("#3b3f46", 0.8),
    "Laranja": ("#ff8a1f", 0.7), "Madeira": ("#c99a5b", 0.8, 0.0, "madeira"), "Metal": ("#9aa3ad", 0.35, 0.8),
    "Corda": ("#c99a5b", 0.9), "ParedeVerde": ("#7cc96a", 0.9, 0.0, "reboco"), "ParedeInt": ("#f6efe2", 0.9, 0.0, "pintura"),
    "Lambri": ("#3aa65a", 0.85, 0.0, "reboco"), "Piso": ("#a9a69f", 0.6, 0.0, "concreto"), "Teto": ("#fbf8f2", 0.9, 0.0, "pintura"),
    "Aluminio": ("#c9ced3", 0.3, 0.9, "aluminio"), "Aco": ("#b9bfc6", 0.3, 0.95), "AcoEsc": ("#3d434b", 0.45, 0.8),
    "Borracha": ("#1b1c1f", 0.85), "Tela": ("#0e1830", 0.25, 0.0, None)}.items()}
M["Vidro"] = L.mat_vidro("MAT_ReeloBikes_Vidro"); M["Vidro"]["tipo"] = ""
M["Luz"] = L.mat_luz("MAT_ReeloBikes_Luz"); M["Luz"]["tipo"] = ""
M["TelaLuz"] = L.mat_luz("MAT_ReeloBikes_TelaLuz", "#ffd54a", 4.0); M["TelaLuz"]["tipo"] = ""
M["TelaFundo"] = L.mat_luz("MAT_ReeloBikes_TelaFundo", "#1c3f8f", 1.2); M["TelaFundo"]["tipo"] = ""

for n in ("SIGN_" + NOME, "FACADE_" + NOME, "PF_Shop_" + NOME):
    c = bpy.data.collections.get(n)
    if c: L.limpar_colecao(c)
col = L.colecao("PF_Shop_" + NOME)
pf = L.vazio("PF_Shop_" + NOME, col)
cs = L.colecao("SIGN_" + NOME, col); cf = L.colecao("FACADE_" + NOME, col)

# ================================================================ PLACA (local: X direita, Z cima, frente −Y)
W, H, FR, FP, PP = 4.6, 2.5, 0.16, 0.15, 0.08
raiz = L.vazio("SIGN_" + NOME, cs, pf)
fr = L.vazio("Frame", cs, raiz)
for n, tam, loc in (("Frame_Topo", (W, FP, FR), (0, -FP / 2, H - FR / 2)), ("Frame_Base", (W, FP, FR), (0, -FP / 2, FR / 2)),
                    ("Frame_Esq", (FR, FP, H - 2 * FR + 0.02), (-W / 2 + FR / 2, -FP / 2, H / 2)), ("Frame_Dir", (FR, FP, H - 2 * FR + 0.02), (W / 2 - FR / 2, -FP / 2, H / 2))):
    L.caixa_bevel(n, cs, fr, tam, loc, M["Amarelo"], bevel=0.025)
fi = 0.035
for n, tam, loc in (("Friso_Topo", (W - 2 * FR + 0.02, 0.05, fi), (0, -PP - 0.02, H - FR - fi / 2)), ("Friso_Base", (W - 2 * FR + 0.02, 0.05, fi), (0, -PP - 0.02, FR + fi / 2)),
                    ("Friso_Esq", (fi, 0.05, H - 2 * FR), (-W / 2 + FR + fi / 2, -PP - 0.02, H / 2)), ("Friso_Dir", (fi, 0.05, H - 2 * FR), (W / 2 - FR - fi / 2, -PP - 0.02, H / 2))):
    L.caixa_bevel(n, cs, fr, tam, loc, M["Marinho"], bevel=0.01, seg=1)
for i, (x, z) in enumerate(((-W / 2 + FR / 2, H - FR / 2), (W / 2 - FR / 2, H - FR / 2), (-W / 2 + FR / 2, FR / 2), (W / 2 - FR / 2, FR / 2))):
    L.parafuso(f"Parafuso_{i}", cs, fr, (x, -FP - 0.012, z), M["Aco"])
bp = L.vazio("BackPanel", cs, raiz)
L.caixa_bevel("Painel", cs, bp, (W - 2 * FR + 0.04, PP, H - 2 * FR + 0.04), (0, -PP / 2, H / 2), M["Verde"], bevel=0.01, seg=1)
f0 = -PP
de = L.vazio("Decorative_Elements", cs, raiz)
# morros verde-claro e a estrada cinza com faixa tracejada, cruzando a base do painel
L.poligono("Morro_Esq", cs, de, [(-2.14, 0.17), (-0.2, 0.17), (-0.7, 0.48), (-1.4, 0.7), (-2.14, 0.82)], 0.012, (0, f0, 0), M["VerdeClaro"], bevel=0.004)
L.poligono("Morro_Dir", cs, de, [(0.4, 0.17), (2.14, 0.17), (2.14, 0.9), (1.6, 0.74), (0.9, 0.4)], 0.012, (0, f0, 0), M["VerdeClaro"], bevel=0.004)
est = [(-2.14, 0.17), (2.14, 0.17), (2.14, 0.36), (1.0, 0.42), (0.0, 0.38), (-1.0, 0.44), (-2.14, 0.4)]
L.poligono("Estrada", cs, de, est, 0.022, (0, f0, 0), M["Asfalto"], bevel=0.005)
for k in range(9):
    x = -1.95 + k * 0.48
    L.caixa_bevel(f"Estrada_Faixa_{k}", cs, de, (0.22, 0.012, 0.03), (x, f0 - 0.026, 0.31 + 0.02 * math.sin(k)), M["Branco"], bevel=0.005, seg=1)
def elipse(cx, cz, rx, rz, n=18): return [(cx + rx * math.cos(2 * math.pi * k / n), cz + rz * math.sin(2 * math.pi * k / n)) for k in range(n)]
for i, (cx, cz, rx, rz) in enumerate(((1.5, 2.02, 0.3, 0.12), (1.75, 2.09, 0.2, 0.11), (-1.25, 2.04, 0.22, 0.08))):
    L.poligono(f"Nuvem_{i}", cs, de, elipse(cx, cz, rx, rz), 0.018, (0, f0, 0), M["Branco"], bevel=0.006)
# linhas de velocidade (atrás do BIKES, saindo para a direita)
for i, (z, x0, x1) in enumerate(((1.06, 1.45, 2.0), (0.86, 1.55, 2.05), (0.66, 1.42, 1.9))):
    L.curva_tubo(f"Velocidade_{i}", cs, de, [Vector((x0, f0 - 0.012, z)), Vector(((x0 + x1) / 2, f0 - 0.012, z + 0.015)), Vector((x1, f0 - 0.012, z))], 0.017, M["Branco"])
tm = L.vazio("Text_Main", cs, raiz)
L.palavra("REELO", cs, tm, "REELO", "LilitaOne-Regular", 0.66, 0.10, (0.05, f0, 1.66), M["Creme"], M["Marinho"], contorno=0.045, inclina=[3, -2, 2, -3, 2], sobe=[0.0, 0.02, 0.0, 0.02, 0.0])
L.palavra("BIKES", cs, tm, "BIKES", "LilitaOne-Regular", 0.92, 0.13, (0.02, f0, 0.9), M["Amarelo"], M["Marinho"], contorno=0.05, inclina=[-3, 2, -2, 3, -2], sobe=[0.0, 0.03, 0.0, 0.03, 0.0])
lg = L.vazio("Logo_Main", cs, raiz)
coroa = [(-0.2, 0.0), (0.2, 0.0), (0.22, 0.2), (0.11, 0.1), (0.0, 0.24), (-0.11, 0.1), (-0.22, 0.2)]
L.poligono("Coroa_Contorno", cs, lg, [(x * 1.18, z * 1.18 - 0.02) for x, z in coroa], 0.05, (0.17, f0, 2.04), M["Marinho"], bevel=0.006)
L.poligono("Coroa", cs, lg, coroa, 0.09, (0.17, f0, 2.04), M["Amarelo"], bevel=0.01)
ts = L.vazio("Text_Secondary", cs, raiz)
pz = 0.2
L.caixa_bevel("Plaquinha_Madeira", cs, ts, (2.05, 0.05, 0.34), (0.12, f0 - 0.16, pz + 0.17), M["Madeira"], bevel=0.02)
L.texto("Bicicletaria", cs, ts, "Bicicletaria · Manobras", "LilitaOne-Regular", 0.19, 0.02, (0.12, f0 - 0.195, pz + 0.165), M["Marinho"], bevel=0.003)
for i, x in enumerate((-0.72, 0.96)):
    L.curva_tubo(f"Corda_{i}", cs, ts, [Vector((x, f0 - 0.16, pz + 0.34)), Vector((x + 0.02, f0 - 0.18, pz + 0.47)), Vector((x, f0 - 0.15, pz + 0.58))], 0.012, M["Corda"])
    L.cilindro(f"Argola_{i}", cs, ts, 0.025, 0.02, (x, f0 - 0.19, pz + 0.3), M["Aco"], rot=(math.radians(90), 0, 0), seg=10)
# Icon_Left: roda de BMX de verdade (asset), 1,5× (Ø 0,76 m), inclinada saindo pela borda esquerda
il = L.vazio("Icon_Left", cs, raiz, (-1.98, f0 - 0.3, 1.3)); il.rotation_euler = (0, math.radians(-10), math.radians(-14))
R.peca_bmx("Roda_BMX", cs, il, "Vermelha", "Front Wheel", (0, 0, 0), rot=(0, 0, 90), esc=2.1)
for i, (a, r) in enumerate(((30, 0.62), (60, 0.66), (90, 0.62))):
    aa = math.radians(a)
    L.curva_tubo(f"Giro_{i}", cs, il, [Vector((r * math.cos(aa - 0.25), -0.05, r * math.sin(aa - 0.25))), Vector((r * math.cos(aa), -0.05, r * math.sin(aa))), Vector((r * math.cos(aa + 0.25), -0.05, r * math.sin(aa + 0.25)))], 0.014, M["Branco"])
# Icon_Right: coroa (catraca) de verdade + chave de boca cruzada, no canto direito de baixo
ir = L.vazio("Icon_Right", cs, raiz, (1.95, f0 - 0.26, 0.62)); ir.rotation_euler = (0, math.radians(14), math.radians(22))
R.peca_bmx("Catraca", cs, ir, "Azul", "Dental wheel", (0, 0, 0), rot=(0, 0, 90), esc=3.8)
R.chave_boca("Chave", cs, ir, (0.02, -0.07, 0.02), (0, -38, 0), 0.85, M["Aco"])
mb = L.vazio("Mounting_Brackets", cs, raiz)
for i, (x, z) in enumerate(((-1.6, 0.55), (1.6, 0.55), (-1.6, 1.95), (1.6, 1.95))):
    L.caixa_bevel(f"Suporte_{i}", cs, mb, (0.08, 0.3, 0.08), (x, 0.15, z), M["Metal"], bevel=0.01, seg=1)
    L.caixa_bevel(f"Suporte_{i}_chapa", cs, mb, (0.18, 0.02, 0.18), (x, 0.3, z), M["Metal"], bevel=0.005, seg=1)
cl = L.caixa_bevel("Collider", cs, raiz, (W + 0.3, 0.75, H + 0.1), (0, -0.075, H / 2), None, bevel=0); cl.display_type = 'WIRE'; cl.hide_render = True
raiz.location = (0.0, 0.3, PLACA_Z); raiz.rotation_euler = (0, 0, math.radians(180))

# ================================================================ FACHADA + LOJA
fa = L.vazio("FACADE_" + NOME, cf, pf)
def cx(n, x0, x1, y0, y1, z0, z1, m, bevel=0.0, pai=None, rot=(0, 0, 0)):
    return K.caixa(cf, pai or fa, n, x0, x1, y0, y1, z0, z1, M[m], bevel=bevel, rot=rot)
pw, mq, lj = K.casca(NOME, cf, fa, M, M["ParedeVerde"], M["Marinho"], M["Amarelo"], M["Verde"], M["Lambri"], M["Amarelo"], M["ParedeInt"], M["Piso"], M["Teto"], alt=ALT_PAREDE)
# corrente de elos na testeira da marquise (elos alternados em aço e marinho, deitados)
def elo(n, pai, c, m, comp=0.2, alt=0.085, r=0.012):
    pts = []
    for k in range(16):
        a = math.pi / 2 + math.pi * k / 15
        pts.append(Vector((c.x - comp / 2 + alt / 2 + (alt / 2) * math.cos(a), c.y, c.z + (alt / 2) * math.sin(a))))
    for k in range(16):
        a = -math.pi / 2 + math.pi * k / 15
        pts.append(Vector((c.x + comp / 2 - alt / 2 + (alt / 2) * math.cos(a), c.y, c.z + (alt / 2) * math.sin(a))))
    cu = bpy.data.curves.new(n, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = 2
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for p, v in zip(sp.points, pts): p.co = (v.x, v.y, v.z, 1)
    sp.use_cyclic_u = True
    return L.ligar(bpy.data.objects.new(n, cu), cf, pai, m)
for k in range(24):
    x = -3.65 + k * 0.318
    elo(f"Marquise_Elo_{k}", mq, Vector((x, 1.575, 2.33)), M["Aco"] if k % 2 == 0 else M["Marinho"], alt=0.085 if k % 2 == 0 else 0.06)
# pintura: roda e vento pintados em relevo baixo na parede alta (fora da placa: x −2,3..2,3)
for i, (x0, z0) in enumerate([] if SUFIXO else ((-4.4, 4.2), (2.9, 3.6))):
    L.curva_tubo(f"Vento_Parede_{i}", cf, pw, [Vector((x0, 0.035, z0)), Vector((x0 + 0.6, 0.035, z0 + 0.25)), Vector((x0 + 1.4, 0.035, z0 + 0.1))], 0.022, M["Branco"])

# ---------------------------------------------------------------- loja por dentro
RX0, RX1, RY0, RH = K.RX0, K.RX1, K.RY0, K.RH
# parede da ESQUERDA de quem entra (+x): 5 BMX penduradas pela roda da frente, perpendiculares à parede
for i, (y, cor) in enumerate(((-3.25, "Vermelha"), (-2.68, "Azul"), (-2.11, "Lilas"), (-1.54, "Preta"), (-0.97, "Vermelha"))):
    g = R.bmx(f"Loja_BMX_Parede_{i}", cf, lj, cor, (0, 0, 0), rot=(-90, 0, 90))
    # gancho no aro da roda da frente (topo), a 2,85 m; a roda encosta a 4 cm da parede
    bpy.context.view_layer.update()
    a, b = R.bounds([o for o in g.children if o.type == 'MESH'])
    g.location = (RX1 - 0.04 - b.x, y - (a.y + b.y) / 2, 2.82 - b.z)
    R.gancho_parede(f"Loja_Gancho_BMX_{i}", cf, lj, (RX1 - 0.005, y, 2.86), (-1, 0, 0), comp=0.3, m=M["AcoEsc"])
# rack de rodas no chão embaixo das bikes (calha de aço com 6 rodas em pé)
cx("Rack_Rodas_Base", RX1 - 0.42, RX1 - 0.12, -3.45, -0.85, 0.0, 0.04, "AcoEsc", 0.01, pai=lj)
for k in range(7):
    y = -3.42 + k * 0.42
    cx(f"Rack_Rodas_Divisoria_{k}", RX1 - 0.42, RX1 - 0.12, y - 0.01, y + 0.01, 0.04, 0.3, "AcoEsc", 0.004, pai=lj)
for k in range(6):
    y = -3.21 + k * 0.42
    R.peca_bmx(f"Loja_Roda_Rack_{k}", cf, lj, ("Azul", "Vermelha", "Lilas", "Preta", "Azul", "Lilas")[k], "Front Wheel" if k % 2 else "Back Wheel", (RX1 - 0.27, y, 0.04 + 0.254), rot=(0, 0, 90))
# parede da DIREITA (−x): painel perfurado (asset) cheio de peças
R.prop("Loja_Painel_Pecas", cf, lj, "Painel_perfurado_de_parede", (RX0 + 0.04, -2.15, 0.75), tam=3.3, eixo=1)
PZ = {"top": 1.86, "meio": 1.4, "baixo": 0.98}
for i, (y, cor) in enumerate(((-3.45, "Vermelha"), (-2.6, "Azul"), (-1.75, "Lilas"), (-0.9, "Preta"))):
    R.gancho_parede(f"Loja_Gancho_Guidao_{i}", cf, lj, (RX0 + 0.08, y, PZ["top"] + 0.12), (1, 0, 0), comp=0.16, m=M["AcoEsc"])
    R.peca_bmx(f"Loja_Guidao_{i}", cf, lj, cor, "Bars", (RX0 + 0.2, y, PZ["top"]), rot=(0, 0, 90))
for i, (y, cor) in enumerate(((-3.5, "Preta"), (-3.0, "Vermelha"), (-2.5, "Azul"))):
    R.gancho_parede(f"Loja_Gancho_Selim_{i}", cf, lj, (RX0 + 0.08, y, PZ["meio"] + 0.02), (1, 0, 0), comp=0.16, m=M["AcoEsc"])
    R.peca_bmx(f"Loja_Selim_{i}", cf, lj, cor, "Seat", (RX0 + 0.15, y, PZ["meio"] + 0.08), rot=(0, 0, 0))
for i, (y, cor) in enumerate(((-1.95, "Preta"), (-1.55, "Vermelha"), (-1.15, "Azul"))):
    R.gancho_parede(f"Loja_Gancho_Pedal_{i}", cf, lj, (RX0 + 0.08, y, PZ["meio"] + 0.1), (1, 0, 0), comp=0.14, m=M["AcoEsc"])
    for k in range(2):
        R.peca_bmx(f"Loja_Pedal_{i}_{k}", cf, lj, cor, "Pedal", (RX0 + 0.13, y, PZ["meio"] - 0.02 - k * 0.12), rot=(0, 90, 0), k=k)
for i, (y, cor) in enumerate(((-0.75, "Lilas"),)):
    R.gancho_parede(f"Loja_Gancho_Manopla_{i}", cf, lj, (RX0 + 0.08, y, PZ["meio"] + 0.06), (1, 0, 0), comp=0.14, m=M["AcoEsc"])
    for k in range(2):
        R.peca_bmx(f"Loja_Manopla_{i}_{k}", cf, lj, cor, "Grip", (RX0 + 0.12, y - 0.05 + k * 0.1, PZ["meio"] - 0.1), rot=(0, 0, 0), k=k)
for i, (y, cor) in enumerate(((-3.45, "Azul"), (-3.0, "Vermelha"), (-2.55, "Lilas"))):
    R.gancho_parede(f"Loja_Gancho_Coroa_{i}", cf, lj, (RX0 + 0.08, y, PZ["baixo"] + 0.06), (1, 0, 0), comp=0.12, m=M["AcoEsc"])
    R.peca_bmx(f"Loja_Coroa_{i}", cf, lj, cor, "Dental wheel", (RX0 + 0.12, y, PZ["baixo"]), rot=(0, 0, 0))
for i, (y, cor) in enumerate(((-2.0, "Azul"), (-1.45, "Preta"))):
    R.gancho_parede(f"Loja_Gancho_Pedivela_{i}", cf, lj, (RX0 + 0.08, y, PZ["baixo"] + 0.12), (1, 0, 0), comp=0.12, m=M["AcoEsc"])
    R.peca_bmx(f"Loja_Pedivela_{i}", cf, lj, cor, "Crankset", (RX0 + 0.12, y, PZ["baixo"]), rot=(0, 0, 0))
for i, y in enumerate((-0.95, -0.75)):
    R.gancho_parede(f"Loja_Gancho_Peg_{i}", cf, lj, (RX0 + 0.08, y, PZ["baixo"] + 0.08), (1, 0, 0), comp=0.12, m=M["AcoEsc"])
    R.peca_bmx(f"Loja_Peg_{i}", cf, lj, ("Vermelha", "Azul")[i], "Peg", (RX0 + 0.12, y, PZ["baixo"] - 0.06), rot=(90, 0, 0))
# correntes penduradas em laço no fim do painel
for i, y in enumerate((-0.6,)):
    R.gancho_parede(f"Loja_Gancho_Corrente_{i}", cf, lj, (RX0 + 0.08, y, 2.0), (1, 0, 0), comp=0.12, m=M["AcoEsc"])
# prateleira baixa com rodas deitadas (pilha) e caixas de câmara de ar
cx("Prateleira_Pecas", RX0, RX0 + 0.45, -3.6, -0.7, 0.42, 0.46, "Madeira", 0.006, pai=lj)
for k, y in enumerate((-3.6, -0.73)):
    cx(f"Prateleira_Pecas_Pe_{k}", RX0, RX0 + 0.45, y, y + 0.03, 0.0, 0.42, "AcoEsc", 0.004, pai=lj)
for k in range(3):
    R.peca_bmx(f"Loja_Roda_Deitada_{k}", cf, lj, "Preta", "Back Wheel", (RX0 + 0.26, -3.3, 0.46 + 0.06 + k * 0.12), rot=(0, 90, 0))
for k in range(6):
    y = -2.7 + (k % 3) * 0.22; z = 0.46 + (k // 3) * 0.13
    cx(f"Caixa_Camara_{k}", RX0 + 0.08, RX0 + 0.36, y - 0.09, y + 0.09, z, z + 0.12, ("Verde", "Amarelo", "Laranja")[k % 3], 0.008, pai=lj)
    L.texto(f"Caixa_Camara_{k}_Txt", cf, lj, "20\"", "LilitaOne-Regular", 0.05, 0.003, (RX0 + 0.361, y, z + 0.06), M["Marinho"], bevel=0.0, rot=(0, 0, math.radians(90)))
for k in range(2):
    R.peca_bmx(f"Loja_Roda_Prat_{k}", cf, lj, ("Vermelha", "Lilas")[k], "Front Wheel", (RX0 + 0.22, -1.6 + k * 0.55, 0.46 + 0.254), rot=(0, 0, 0))

# fundo, canto direito (−x): bancada de oficina com cavalete e BMX em manutenção
cx("Bancada_Tampo", RX0, RX0 + 1.9, RY0, RY0 + 0.65, 0.88, 0.93, "Madeira", 0.008, pai=lj)
for k, x in enumerate((RX0 + 0.05, RX0 + 1.83)):
    for j, y in enumerate((RY0 + 0.05, RY0 + 0.58)):
        cx(f"Bancada_Pe_{k}_{j}", x, x + 0.05, y, y + 0.05, 0.0, 0.88, "VerdeEsc", 0.006, pai=lj)
cx("Bancada_Gaveteiro", RX0 + 0.1, RX0 + 0.75, RY0 + 0.06, RY0 + 0.6, 0.3, 0.86, "VerdeEsc", 0.01, pai=lj)
for k in range(3):
    z = 0.38 + k * 0.17
    cx(f"Bancada_Gaveta_{k}", RX0 + 0.13, RX0 + 0.72, RY0 + 0.6, RY0 + 0.615, z, z + 0.14, "Verde", 0.005, pai=lj)
    cx(f"Bancada_Puxador_{k}", RX0 + 0.35, RX0 + 0.5, RY0 + 0.615, RY0 + 0.63, z + 0.1, z + 0.115, "Aco", 0.003, pai=lj)
cx("Bancada_Prateleira", RX0 + 0.05, RX0 + 1.85, RY0 + 0.05, RY0 + 0.6, 0.12, 0.15, "Madeira", 0.005, pai=lj)
# torno de bancada
cx("Torno_Base", RX0 + 1.4, RX0 + 1.62, RY0 + 0.45, RY0 + 0.6, 0.93, 0.98, "AcoEsc", 0.01, pai=lj)
cx("Torno_Corpo", RX0 + 1.45, RX0 + 1.57, RY0 + 0.4, RY0 + 0.66, 0.98, 1.08, "Verde", 0.012, pai=lj)
L.cilindro("Loja_Torno_Fuso", cf, lj, 0.012, 0.28, (RX0 + 1.51, RY0 + 0.78, 1.03), M["Aco"], rot=(math.radians(90), 0, 0), seg=12)
# quadro de ferramentas acima da bancada (painel marinho com chaves)
cx("Quadro_Ferramentas", RX0 + 0.1, RX0 + 1.8, RY0, RY0 + 0.02, 1.2, 2.1, "Marinho", 0.006, pai=lj)
for k in range(6):
    R.chave_boca(f"Loja_Chave_{k}", cf, lj, (RX0 + 0.3 + k * 0.25, RY0 + 0.05, 1.7), (90, 90, 0), 0.18 + k * 0.025, M["Aco"])
L.cilindro("Loja_Bomba_Ar", cf, lj, 0.035, 0.6, (RX0 + 1.75, RY0 + 0.2, 0.3), M["Amarelo"], seg=20, bevel=0.005)
# cavalete de manutenção com a BMX presa pelo canote, roda traseira a 25 cm do chão
xc, yc = -2.7, -2.35
L.cilindro("Loja_Cavalete_Coluna", cf, lj, 0.025, 1.25, (xc, yc, 0.65), M["AcoEsc"], seg=16)
for k in range(3):
    a = math.radians(90 + k * 120)
    L.curva_tubo(f"Loja_Cavalete_Pe_{k}", cf, lj, [Vector((xc, yc, 0.08)), Vector((xc + 0.22 * math.cos(a), yc + 0.22 * math.sin(a), 0.03)), Vector((xc + 0.42 * math.cos(a), yc + 0.42 * math.sin(a), 0.015))], 0.016, M["AcoEsc"])
cx("Cavalete_Braco", xc - 0.02, xc + 0.02, yc - 0.02, yc + 0.32, 1.22, 1.26, "AcoEsc", 0.006, pai=lj)
cx("Cavalete_Garra", xc - 0.045, xc + 0.045, yc + 0.28, yc + 0.38, 1.18, 1.3, "Verde", 0.012, pai=lj)
gm = R.bmx("Loja_BMX_Manutencao", cf, lj, "Azul", (0, 0, 0), rot=(0, 0, 0))
bpy.context.view_layer.update()
selim = next(o for o in gm.children if "Iron_Bar" in o.name)
a, b = R.bounds([selim]); c = (a + b) / 2
gm.location = (xc - c.x, yc + 0.33 - c.y, 1.24 - c.z)

# fundo, canto esquerdo (+x): caixa (balcão do asset, frente decorada para a porta, vendedor atrás) com a registradora e o relógio na parede
bc = R.prop("Loja_Balcao_Caixa", cf, lj, "balcao_da_caixa_registradora", (3.2, -2.75, 0.0), rot=(0, 0, 180), tam=1.9, eixo=0)
bpy.context.view_layer.update(); a, b = R.bounds([o for o in bc.children if o.type == 'MESH'])
R.prop("Loja_Registradora", cf, lj, "caixa_registradora", (2.8, (a.y + b.y) / 2, b.z), rot=(0, 0, 0), tam=0.42, eixo=0)
R.prop("Loja_Relogio", cf, lj, "relogio", (3.45, RY0 + 0.03, 2.35), rot=(-90, 0, 0), tam=0.36, eixo=0, base="centro")
R.prop("Loja_Radio", cf, lj, "radio", (3.55, (a.y + b.y) / 2, b.z), rot=(0, 0, -20), tam=0.3, eixo=0)

# fundo, meio: TV de MANOBRAS (catálogo à venda) com moldura e a coroa da marca em cima
cx("TV_Moldura", -1.0, 1.0, RY0, RY0 + 0.07, 1.35, 2.5, "Marinho", 0.02, pai=lj)
cx("TV_Tela", -0.94, 0.94, RY0 + 0.07, RY0 + 0.075, 1.41, 2.44, "TelaFundo", pai=lj)
L.texto("TV_Titulo", cf, lj, "MANOBRAS", "LilitaOne-Regular", 0.24, 0.006, (0.0, RY0 + 0.08, 2.2), M["TelaLuz"], bevel=0.0, rot=(0, 0, math.pi))
for k, s in enumerate(("Empinar · Manual · Bunny Hop 180", "X-Up · Barspin · Tailwhip", "Backflip · Superman")):
    L.texto(f"TV_Linha_{k}", cf, lj, s, "LilitaOne-Regular", 0.085, 0.004, (0.0, RY0 + 0.08, 1.92 - k * 0.15), M["Branco"], bevel=0.0, rot=(0, 0, math.pi))
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
L.poligono("Loja_Coroa_Fundo", cf, lj, [(px * 0.55, pz * 0.55) for px, pz in coroa], 0.03, (0.0, RY0 + 0.02, 2.58), M["Amarelo"], bevel=0.004).rotation_euler = (0, 0, math.pi)
L.texto("Loja_Letreiro_Fundo", cf, lj, "REELO BIKES", "LilitaOne-Regular", 0.16, 0.03, (0.0, RY0 + 0.03, 1.12), M["Verde"], bevel=0.004, rot=(0, 0, math.pi))

# duas BMX de vitrine perto do vidro, viradas para a rua (fora do corredor da porta: x −0,85..0,85)
R.bmx("Loja_BMX_Vitrine_0", cf, lj, "Lilas", (2.45, -0.95, 0.0), rot=(0, 0, 125))
R.bmx("Loja_BMX_Vitrine_1", cf, lj, "Vermelha", (-1.75, -0.95, 0.0), rot=(0, 0, 235))
for k, (x, y) in enumerate(((2.45, -0.95), (-1.75, -0.95))):
    L.cilindro(f"Loja_Tapete_Vitrine_{k}", cf, lj, 0.62, 0.012, (x, y, 0.006), M["Verde"], seg=48, bevel=0.004)

# ---------------------------------------------------------------- calçada: paraciclo com 2 BMX e calibrador
ex = L.vazio("Calcada_Bikes", cf, fa)
for k in range(3):
    x = 2.6 + k * 0.7
    L.curva_tubo(f"Paraciclo_{k}", cf, ex, [Vector((x, 2.05, 0.0)), Vector((x, 2.05, 0.62)), Vector((x + 0.06, 2.05, 0.8)), Vector((x + 0.39, 2.05, 0.82)), Vector((x + 0.45, 2.05, 0.62)), Vector((x + 0.45, 2.05, 0.0))], 0.024, M["Amarelo"], res=10)
R.bmx("Calcada_BMX_0", cf, ex, "Azul", (2.83, 2.05 - 0.07, 0.0), rot=(0, 0, 90))
R.bmx("Calcada_BMX_1", cf, ex, "Preta", (4.23, 2.05 + 0.07, 0.0), rot=(0, 0, -90))
cx("Calibrador_Coluna", -4.55, -4.35, 0.75, 0.95, 0.0, 1.15, "Verde", 0.03, pai=ex)
cx("Calibrador_Painel", -4.53, -4.37, 0.94, 0.97, 0.85, 1.05, "Marinho", 0.008, pai=ex)
L.cilindro("Calcada_Calibrador_Mostrador", cf, ex, 0.045, 0.01, (-4.45, 0.975, 0.95), M["Branco"], rot=(math.radians(90), 0, 0), seg=24)
L.curva_tubo("Calcada_Calibrador_Mangueira", cf, ex, [Vector((-4.36, 0.85, 0.9)), Vector((-4.2, 1.0, 0.6)), Vector((-4.25, 0.98, 0.25)), Vector((-4.38, 0.9, 0.45))], 0.009, M["Borracha"])

# ---------------------------------------------------------------- acabamento PBR, contexto e posição da loja
cont = R.acabamento(pf)
if not SUFIXO: K.contexto(NOME, OX)
pf.location = (OX, 0, 0)
bpy.context.view_layer.update()
print("bicicletaria pronta:", len(col.all_objects), "objetos; triângulos placa", L.triangulos(cs), "fachada+loja", L.triangulos(cf), "acabamento", cont)
bpy.ops.wm.save_mainfile()
