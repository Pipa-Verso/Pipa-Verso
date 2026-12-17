# SIGN_ReeloPipas — placa 3D da Reelo Pipas (guia de fachadas, referência ref_0): moldura laranja/amarela com
# parafusos, painel azul céu com vento, nuvens, morro e casinhas em relevo baixo, "REELO" creme e "PIPAS" laranja
# (a maior massa) com contorno azul-marinho atrás, coroa em cima, plaquinha de madeira "Loja de Pipas" pendurada,
# pipa grande à esquerda e carretel à direita saindo da placa, linha ligando os dois, suportes até a parede.
# Também monta a frente da Casa_G121 (medidas do Unity) só como contexto de escala (coleção _Contexto_G121).
import bpy, math, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)
from mathutils import Vector

W, H = 4.6, 2.5                  # placa (m)
FR, FP = 0.16, 0.15              # moldura: largura da face, profundidade
PP = 0.08                        # painel: profundidade
NOME = "SIGN_ReeloPipas"

C = {k: L.mat("MAT_ReeloPipas_" + k, v, *a) for k, (v, *a) in {
    "Ceu": ("#3fa9ee", 0.8), "CeuClaro": ("#9fdcff", 0.8), "Laranja": ("#ff8a1f", 0.7), "Amarelo": ("#ffc93c", 0.7),
    "Creme": ("#fff3df", 0.75), "Marinho": ("#1d2b57", 0.7), "Branco": ("#ffffff", 0.8), "Verde": ("#56c04a", 0.85),
    "VerdeClaro": ("#9bd84b", 0.85), "Vermelho": ("#e8432e", 0.7), "Azul": ("#2f6fe0", 0.7), "Madeira": ("#d9a86c", 0.85),
    "MadeiraEsc": ("#a8743e", 0.85), "Metal": ("#9aa3ad", 0.35, 0.8), "Corda": ("#c99a5b", 0.9), "Linha": ("#f4f1ea", 0.9),
    "Casa1": ("#f28c38", 0.85), "Casa2": ("#3cb3a8", 0.85), "Casa3": ("#f5c542", 0.85), "Telhado": ("#c4573a", 0.85)}.items()}

col = L.colecao(NOME); L.limpar_colecao(col)
raiz = L.vazio(NOME, col)

# ------------------------------------------------ Frame (moldura laranja com friso amarelo e parafusos nos cantos)
fr = L.vazio("Frame", col, raiz)
for nome, tam, loc in (("Frame_Topo", (W, FP, FR), (0, -FP / 2, H - FR / 2)), ("Frame_Base", (W, FP, FR), (0, -FP / 2, FR / 2)),
                       ("Frame_Esq", (FR, FP, H - 2 * FR + 0.02), (-W / 2 + FR / 2, -FP / 2, H / 2)), ("Frame_Dir", (FR, FP, H - 2 * FR + 0.02), (W / 2 - FR / 2, -FP / 2, H / 2))):
    L.caixa_bevel(nome, col, fr, tam, loc, C["Laranja"], bevel=0.025)
fi = 0.035   # friso amarelo por dentro da moldura
for nome, tam, loc in (("Friso_Topo", (W - 2 * FR + 0.02, 0.05, fi), (0, -PP - 0.02, H - FR - fi / 2)), ("Friso_Base", (W - 2 * FR + 0.02, 0.05, fi), (0, -PP - 0.02, FR + fi / 2)),
                       ("Friso_Esq", (fi, 0.05, H - 2 * FR), (-W / 2 + FR + fi / 2, -PP - 0.02, H / 2)), ("Friso_Dir", (fi, 0.05, H - 2 * FR), (W / 2 - FR - fi / 2, -PP - 0.02, H / 2))):
    L.caixa_bevel(nome, col, fr, tam, loc, C["Amarelo"], bevel=0.01, seg=1)
for i, (x, z) in enumerate(((-W / 2 + FR / 2, H - FR / 2), (W / 2 - FR / 2, H - FR / 2), (-W / 2 + FR / 2, FR / 2), (W / 2 - FR / 2, FR / 2))):
    L.parafuso(f"Parafuso_{i}", col, fr, (x, -FP - 0.012, z), C["Metal"])

# ------------------------------------------------ BackPanel (azul céu, fundo próprio) + relevos baixos do cenário
bp = L.vazio("BackPanel", col, raiz)
L.caixa_bevel("Painel", col, bp, (W - 2 * FR + 0.04, PP, H - 2 * FR + 0.04), (0, -PP / 2, H / 2), C["Ceu"], bevel=0.01, seg=1)
f0 = -PP   # frente do painel
de = L.vazio("Decorative_Elements", col, raiz)
# morro verde com faixa amarela embaixo à esquerda (pintura em relevo baixo)
L.poligono("Morro_Verde", col, de, [(-2.14, 0.17), (-0.6, 0.17), (-1.0, 0.45), (-1.7, 0.72), (-2.14, 0.78)], 0.012, (0, f0, 0), C["Verde"], bevel=0.004)
L.poligono("Morro_Faixa", col, de, [(-2.14, 0.17), (-1.35, 0.17), (-1.85, 0.42), (-2.14, 0.5)], 0.02, (0, f0, 0), C["VerdeClaro"], bevel=0.004)
L.poligono("Morro_Dir", col, de, [(1.45, 0.98), (2.14, 0.98), (2.14, 1.06), (1.8, 1.03)], 0.012, (0, f0, 0), C["Verde"], bevel=0.004)
# casinhas da quebrada à direita (caixas baixas coloridas com telhadinho)
for i, (x, z, w, h, c) in enumerate(((1.62, 1.0, 0.24, 0.22, "Casa1"), (1.85, 1.06, 0.22, 0.28, "Casa2"), (2.04, 0.98, 0.18, 0.2, "Casa3"))):
    L.caixa_bevel(f"Casinha_{i}", col, de, (w, 0.03, h), (x, f0 - 0.015, z + h / 2), C[c], bevel=0.006, seg=1)
    L.caixa_bevel(f"Casinha_{i}_janela", col, de, (w * 0.3, 0.012, h * 0.3), (x, f0 - 0.034, z + h * 0.55), C["Marinho"], bevel=0.003, seg=1)
# nuvens brancas (elipses achatadas)
def elipse(cx, cz, rx, rz, n=18): return [(cx + rx * math.cos(2 * math.pi * k / n), cz + rz * math.sin(2 * math.pi * k / n)) for k in range(n)]
for i, (cx, cz, rx, rz) in enumerate(((1.45, 2.0, 0.32, 0.13), (1.72, 2.07, 0.22, 0.12), (1.25, 1.95, 0.18, 0.08), (-0.95, 2.05, 0.2, 0.07))):
    L.poligono(f"Nuvem_{i}", col, de, elipse(cx, cz, rx, rz), 0.018, (0, f0, 0), C["Branco"], bevel=0.006)
# vento: faixas curvas em relevo (branco e azul claro)
for i, (pts, c, r) in enumerate((
        ([(-1.0, f0 - 0.012, 1.95), (-0.55, f0 - 0.012, 2.12), (-0.1, f0 - 0.012, 2.05)], "Branco", 0.016),
        ([(0.95, f0 - 0.012, 1.55), (1.35, f0 - 0.012, 1.72), (1.85, f0 - 0.012, 1.62)], "Branco", 0.018),
        ([(1.0, f0 - 0.012, 1.45), (1.4, f0 - 0.012, 1.58), (1.8, f0 - 0.012, 1.5)], "CeuClaro", 0.014),
        ([(-1.25, f0 - 0.012, 0.55), (-0.95, f0 - 0.012, 0.42), (-0.7, f0 - 0.012, 0.5)], "Branco", 0.014))):
    L.curva_tubo(f"Vento_{i}", col, de, [Vector(p) for p in pts], r, C[c])

# ------------------------------------------------ Text_Main: "REELO" (creme) e "PIPAS" (laranja, a maior massa)
tm = L.vazio("Text_Main", col, raiz)
p1 = L.palavra("REELO", col, tm, "REELO", "LilitaOne-Regular", 0.70, 0.10, (0.06, f0, 1.62), C["Creme"], C["Marinho"],
               contorno=0.045, inclina=[3, -2, 2, -3, 2], sobe=[0.0, 0.02, 0.0, 0.02, 0.0])
p2 = L.palavra("PIPAS", col, tm, "PIPAS", "LilitaOne-Regular", 0.92, 0.13, (0.02, f0, 0.86), C["Laranja"], C["Marinho"],
               contorno=0.05, inclina=[-3, 2, -2, 3, -2], sobe=[0.0, 0.03, 0.0, 0.03, 0.0])

# ------------------------------------------------ Logo_Main: coroa amarela em cima de REELO, com raios
lg = L.vazio("Logo_Main", col, raiz)
coroa = [(-0.2, 0.0), (0.2, 0.0), (0.22, 0.2), (0.11, 0.1), (0.0, 0.24), (-0.11, 0.1), (-0.22, 0.2)]
L.poligono("Coroa_Contorno", col, lg, [(x * 1.18, z * 1.18 - 0.02) for x, z in coroa], 0.05, (0.18, f0, 2.03), C["Marinho"], bevel=0.006)
L.poligono("Coroa", col, lg, coroa, 0.09, (0.18, f0 - 0.0, 2.03), C["Amarelo"], bevel=0.01)
for i, (x, z, a) in enumerate(((-0.25, 2.12, 35), (-0.33, 2.02, 60), (0.61, 2.12, -35), (0.69, 2.02, -60))):
    L.caixa_bevel(f"Raio_{i}", col, lg, (0.035, 0.03, 0.13), (x, f0 - 0.02, z), C["Amarelo"], bevel=0.01, seg=1, rot=(0, math.radians(a), 0))

# ------------------------------------------------ Text_Secondary: plaquinha de madeira "Loja de Pipas" pendurada por cordas
ts = L.vazio("Text_Secondary", col, raiz)
pz = 0.22
L.caixa_bevel("Plaquinha_Madeira", col, ts, (1.75, 0.05, 0.34), (0.18, f0 - 0.16, pz + 0.17), C["Madeira"], bevel=0.02)
L.texto("Loja_de_Pipas", col, ts, "Loja de Pipas", "LilitaOne-Regular", 0.22, 0.02, (0.18, f0 - 0.195, pz + 0.17), C["Marinho"], bevel=0.003)
for i, x in enumerate((-0.52, 0.88)):
    L.caixa_bevel(f"Traco_{i}a", col, ts, (0.09, 0.012, 0.022), (x + (-0.08 if i == 0 else 0.08), f0 - 0.192, pz + 0.21), C["Laranja"], bevel=0.005, seg=1, rot=(0, math.radians(20 if i == 0 else -20), 0))
    L.caixa_bevel(f"Traco_{i}b", col, ts, (0.09, 0.012, 0.022), (x + (-0.08 if i == 0 else 0.08), f0 - 0.192, pz + 0.13), C["Laranja"], bevel=0.005, seg=1, rot=(0, math.radians(-20 if i == 0 else 20), 0))
for i, x in enumerate((-0.6, 0.96)):
    L.curva_tubo(f"Corda_{i}", col, ts, [Vector((x, f0 - 0.16, pz + 0.34)), Vector((x + 0.02, f0 - 0.18, pz + 0.47)), Vector((x, f0 - 0.15, pz + 0.58))], 0.012, C["Corda"])
    L.cilindro(f"Argola_{i}", col, ts, 0.025, 0.02, (x, f0 - 0.19, pz + 0.3), C["Metal"], rot=(math.radians(90), 0, 0), seg=10)

# ------------------------------------------------ Icon_Left: a pipa grande, com volume, saindo à frente e pela borda esquerda
il = L.vazio("Icon_Left", col, raiz, (-1.62, f0 - 0.2, 1.52)); il.rotation_euler = (0, math.radians(-14), math.radians(8))
A, B = 0.62, 0.86     # meia largura, meia altura do losango
sup, esq, dir_, inf, cen = (0, B), (-A, 0.08), (A, 0.08), (0, -B), (0, 0.08)
for nome, tri, c in (("Pipa_Vela_SupEsq", [sup, esq, cen], "Vermelho"), ("Pipa_Vela_SupDir", [sup, cen, dir_], "Amarelo"),
                     ("Pipa_Vela_InfEsq", [esq, inf, cen], "Amarelo"), ("Pipa_Vela_InfDir", [cen, inf, dir_], "Azul")):
    L.poligono(nome, col, il, tri, 0.03, (0, 0, 0), C[c], bevel=0.006)
L.poligono("Pipa_Faixa", col, il, [(0.0, 0.08), (0.62, 0.08), (0.31, -0.39)], 0.035, (0, -0.002, 0), C["Laranja"], bevel=0.006)
for nome, a, b in (("Pipa_Vareta_V", sup, inf), ("Pipa_Vareta_H", esq, dir_)):
    va, vb = Vector((a[0], -0.045, a[1])), Vector((b[0], -0.045, b[1])); d = vb - va
    o = L.cilindro(nome, col, il, 0.018, d.length, (va + vb) * 0.5, C["Marinho"], seg=10)
    o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
for i, p in enumerate((sup, esq, dir_, inf)):
    L.cilindro(f"Pipa_Ponta_{i}", col, il, 0.03, 0.03, (p[0], -0.05, p[1]), C["Marinho"], rot=(math.radians(90), 0, 0), seg=10)
# rabiola: fitas soltas embaixo
for i, (dx, dz, c, a) in enumerate(((-0.05, -1.0, "Vermelho", 25), (0.05, -1.08, "Amarelo", -15), (-0.12, -1.2, "Azul", 35), (0.1, -1.25, "Laranja", -30))):
    L.caixa_bevel(f"Rabiola_{i}", col, il, (0.09, 0.012, 0.26), (dx, -0.02, dz), C[c], bevel=0.004, seg=1, rot=(0, math.radians(a), 0))

# ------------------------------------------------ Icon_Right: carretel com linha branca, à frente do canto direito
ir = L.vazio("Icon_Right", col, raiz, (1.88, f0 - 0.24, 0.5)); ir.rotation_euler = (math.radians(90), math.radians(28), math.radians(-35))
L.cilindro("Carretel_Abas_Frente", col, ir, 0.34, 0.06, (0, 0, 0.26), C["Laranja"], seg=32, bevel=0.012)
L.cilindro("Carretel_Abas_Tras", col, ir, 0.34, 0.06, (0, 0, -0.26), C["Laranja"], seg=32, bevel=0.012)
L.cilindro("Carretel_Linha", col, ir, 0.27, 0.46, (0, 0, 0), C["Linha"], seg=32)
L.cilindro("Carretel_Eixo", col, ir, 0.08, 0.62, (0, 0, 0), C["MadeiraEsc"], seg=16)
for k in range(4):
    a = math.radians(45 + 90 * k)
    L.cilindro(f"Carretel_Furo_{k}", col, ir, 0.06, 0.02, (0.19 * math.cos(a), 0.19 * math.sin(a), 0.295), C["MadeiraEsc"], seg=14)
# linha da pipa até o carretel (passa por baixo das letras)
L.curva_tubo("Linha_Pipa_Carretel", col, de, [Vector((-1.45, f0 - 0.21, 1.0)), Vector((-1.25, f0 - 0.18, 0.55)), Vector((-0.4, f0 - 0.06, 0.3)), Vector((0.9, f0 - 0.06, 0.32)), Vector((1.6, f0 - 0.2, 0.45))], 0.008, C["Linha"])

# ------------------------------------------------ Mounting_Brackets: suportes até a parede (recuo real de 0,30 m)
mb = L.vazio("Mounting_Brackets", col, raiz)
for i, (x, z) in enumerate(((-1.6, 0.55), (1.6, 0.55), (-1.6, 1.95), (1.6, 1.95))):
    L.caixa_bevel(f"Suporte_{i}", col, mb, (0.08, 0.3, 0.08), (x, 0.15, z), C["Metal"], bevel=0.01, seg=1)
    L.caixa_bevel(f"Suporte_{i}_chapa", col, mb, (0.18, 0.02, 0.18), (x, 0.3, z), C["Metal"], bevel=0.005, seg=1)

# ------------------------------------------------ Collider: uma caixa só para o conjunto (no Unity vira BoxCollider)
cl = L.caixa_bevel("Collider", col, raiz, (W + 0.3, 0.75, H + 0.1), (0, -0.075, H / 2), None, bevel=0)
cl.display_type = 'WIRE'; cl.hide_render = True

# ------------------------------------------------ na fachada da Casa_G121: centro do vidro (x 26), base a 3,25 m, 0,30 m à frente da parede (z 55)
raiz.location = (26.0, 55.3, 3.25); raiz.rotation_euler = (0, 0, math.radians(180))

# ------------------------------------------------ contexto (só referência de escala; não exporta)
cx = L.colecao("_Contexto_G121"); L.limpar_colecao(cx)
M = {k: L.mat("CTX_" + k, v) for k, v in {"Reboco": "#fec350", "Laje": "#f3e9d6", "Vidro": "#2a3a4a", "Metal": "#3a3d40", "Marquise": "#ffe9a8", "Viga": "#8a8f94", "Placa": "#bbbbbb", "Chao": "#b8b2a7", "Rua": "#3c3c3c", "Pessoa": "#e0a96d"}.items()}
def cbox(n, x0, x1, y0, y1, z0, z1, m):
    o = L.caixa_bevel(n, cx, None, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), M[m], bevel=0); return o
cbox("G121_Parede", 20, 30, 48, 55, 0, 5.6, "Reboco"); cbox("G121_Laje", 19.85, 30.15, 47.85, 55.15, 5.6, 6.38, "Laje")
cbox("G121_PortaAco", 22.2, 29.8, 55.0, 55.12, 0, 2.7, "Metal"); cbox("G121_Viga", 22.15, 29.85, 55.0, 55.45, 2.7, 3.2, "Viga")
cbox("G121_Marquise", 21, 29, 55.1, 56.5, 2.31, 2.39, "Marquise"); cbox("G121_Vidro_Alto", 22.35, 29.65, 55.03, 55.04, 3.2, 4.9, "Vidro")
pa = cbox("G121_PlacaAntiga_SAI", 21, 29, 55.12, 55.2, 3.3, 4.2, "Placa"); pa.display_type = "WIRE"; cbox("G121_Porta", 20.5, 21.71, 54.94, 55.02, 0, 2.23, "Metal")
cbox("Calcada", 17, 33, 55, 58, -0.1, 0.0, "Chao"); cbox("Rua", 17, 33, 58, 66, -0.12, -0.02, "Rua")
p = L.cilindro("Pessoa_1_45m", cx, None, 0.2, 1.45, (24.0, 57.2, 0.725), M["Pessoa"], seg=16)
bpy.context.view_layer.update()
print("placa pronta:", NOME, "objetos:", len(col.all_objects), "triângulos:", L.triangulos(col))
