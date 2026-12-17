# FACADE_BarbeariaDaQuebrada — a fachada da Casa_G124 (parte da barbearia, x 35,63..41,69) repete a identidade da placa
# (guia, seção 06: vermelho + azul-marinho + creme, tijolinho, barber pole, dourado). Coordenadas = Unity (X=x, Y=z, Z=y):
# parede baixa em y 54,61 (0..2,8 m), frente da laje em y 55,11 (2,8..6,38 m), vidros a partir de 1,3 m (x ≥ 36,88),
# porta x 39,27..40,28 (0..2,14), toldo x 38,37..41,17 (2,14..2,97 m, sai até y 56,34). O toldo novo substitui o cinza.
import bpy, math, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)
from mathutils import Vector

M = {k: L.mat("MAT_Barbearia_" + k, v, *a) for k, (v, *a) in {
    "Vermelho": ("#d7322b", 0.7), "VermelhoEsc": ("#a62222", 0.75), "Creme": ("#f6e6c6", 0.8), "Marinho": ("#1d2b57", 0.7),
    "Laranja": ("#ff9a1c", 0.7), "Dourado": ("#d9a43a", 0.35, 0.85), "Branco": ("#fbfaf6", 0.6), "Azul": ("#2459c9", 0.6),
    "Preto": ("#1b1b20", 0.45, 0.3), "Metal": ("#9aa3ad", 0.35, 0.8), "Parede": ("#fada75", 0.9), "Lousa": ("#24302b", 0.9), "Madeira": ("#a8743e", 0.85)}.items()}

col = L.colecao("FACADE_BarbeariaDaQuebrada"); L.limpar_colecao(col)
o = bpy.data.objects.get("PF_Shop_BarbeariaDaQuebrada")
if o: bpy.data.objects.remove(o, do_unlink=True)
fa = L.vazio("FACADE_BarbeariaDaQuebrada", col)
def caixa(n, x0, x1, y0, y1, z0, z1, m, bevel=0.0, pai=None, rot=(0, 0, 0)):
    return L.caixa_bevel(n, col, pai or fa, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), M[m], bevel=bevel, seg=1, rot=rot)
def grupo(n): return L.vazio(n, col, fa)
def frente(o): o.rotation_euler = (0, 0, math.radians(180)); return o

# ------------------------------------------------ parede baixa: pilar com listras de barber pole, rodapé marinho com filete creme
pw = grupo("Pintura_Parede")
YP = 54.61
YF2 = 55.01            # frente nova da parede baixa: na frente do vidro escuro original (y 54,64..55,0), que sai no Unity
JX0, JX1, JZ0, JZ1 = 35.95, 38.15, 0.95, 2.45        # vão da janela de vidro (entre a quina e o toldo)
for i, (a, b, z0, z1) in enumerate(((35.6, JX0, 0.0, 2.8), (JX1, 39.15, 0.0, 2.8), (JX0, JX1, 0.0, JZ0), (JX0, JX1, JZ1, 2.8), (40.4, 41.69, 0.0, 2.8))):
    caixa(f"Parede_Frente_{i}", a, b, YF2, YF2 + 0.03, z0, z1, "Marinho", pai=pw)
for i, (a, b) in enumerate(((35.6, JX0), (JX1, 39.15), (40.4, 41.69))):
    caixa(f"Rodape_Filete_{i}", a, b, YF2 + 0.03, YF2 + 0.036, 1.12, 1.17, "Creme", pai=pw)
for i, x in enumerate((35.6, 41.66)):          # retornos das quinas até a parede da casa
    caixa(f"Parede_Retorno_{i}", x, x + 0.03, YP, YF2 + 0.03, 0.0, 2.8, "Marinho", pai=pw)

# ------------------------------------------------ frente da laje (atrás da placa): tijolinho vermelho, faixa marinho e filete dourado
lj = grupo("Pintura_Laje")
YL = 55.11
caixa("Laje_Vermelho", 35.5, 41.7, YL, YL + 0.02, 2.8, 6.38, "Vermelho", pai=lj)
caixa("Laje_Faixa_Topo", 35.5, 41.7, YL + 0.02, YL + 0.04, 6.05, 6.38, "Marinho", pai=lj)
caixa("Laje_Filete_Topo", 35.5, 41.7, YL + 0.02, YL + 0.045, 5.98, 6.03, "Dourado", pai=lj)
caixa("Laje_Faixa_Base", 35.5, 41.7, YL + 0.02, YL + 0.04, 2.8, 3.02, "Marinho", pai=lj)
for r in range(10):      # juntas de tijolo (só nas margens que a placa não cobre)
    z = 3.1 + r * 0.29
    for x0, x1 in ((35.5, 36.2), (41.15, 41.7)):
        caixa(f"Laje_Junta_{r}_{x0:.0f}", x0, x1, YL + 0.02, YL + 0.028, z, z + 0.02, "VermelhoEsc", pai=lj)
        xj = x0 + (0.3 if r % 2 else 0.12)
        caixa(f"Laje_Junta_V_{r}_{x0:.0f}", xj, xj + 0.02, YL + 0.02, YL + 0.028, z + 0.02, z + 0.29, "VermelhoEsc", pai=lj)

# ------------------------------------------------ toldo listrado vermelho e branco com babado (substitui o toldo cinza, mesma medida)
td = grupo("Toldo_Listrado")
X0, X1, YT0, YT1, ZT0, ZT1 = 38.37, 41.17, 54.64, 56.34, 2.97, 2.14
ang = math.atan2(ZT0 - ZT1, YT1 - YT0); comp = math.hypot(YT1 - YT0, ZT0 - ZT1)
n = 8; w = (X1 - X0) / n
for i in range(n):
    L.caixa_bevel(f"Toldo_Lona_{i}", col, td, (w + 0.002, comp, 0.025), (X0 + w * (i + 0.5), (YT0 + YT1) / 2, (ZT0 + ZT1) / 2),
                  M["Vermelho" if i % 2 == 0 else "Branco"], bevel=0.0, seg=1, rot=(-ang, 0, 0))
    babado = [(-w / 2, 0.0), (w / 2, 0.0)] + [(w / 2 * math.cos(t), -0.07 - 0.07 * math.sin(t)) for t in [math.radians(a) for a in range(0, 181, 30)]]
    frente(L.poligono(f"Toldo_Babado_{i}", col, td, babado, 0.015, (X0 + w * (i + 0.5), YT1 + 0.01, ZT1), M["Vermelho" if i % 2 == 0 else "Branco"], bevel=0.0))
caixa("Toldo_Barra_Frente", X0 - 0.02, X1 + 0.02, YT1 - 0.02, YT1 + 0.03, ZT1 - 0.02, ZT1 + 0.03, "Marinho", pai=td)
for i, x in enumerate((X0 + 0.05, X1 - 0.05)):
    L.curva_tubo(f"Toldo_Braco_{i}", col, td, [Vector((x, YT0 + 0.02, ZT1 - 0.35)), Vector((x, YT1 - 0.05, ZT1 + 0.02))], 0.015, M["Metal"])

# ------------------------------------------------ moldura marinho da porta com cantos dourados


# ------------------------------------------------ porta de vidro transparente no lugar da porta de madeira, com o salão por dentro
VID = L.mat_vidro("MAT_Barbearia_Vidro"); LUZ = L.mat_luz("MAT_Barbearia_Luz")
M["Aluminio"] = L.mat("MAT_Barbearia_Aluminio", "#c9ced3", 0.3, 0.9); M["Espelho"] = L.mat("MAT_Barbearia_Espelho", "#e9eef2", 0.02, 1.0)
M["FundoLoja"] = L.mat("MAT_Barbearia_FundoLoja", "#5a3a26", 0.7)
vt, YF, YV = L.vitrine("Porta_Vidro_Barbearia", col, fa, 39.27, 40.28, 54.61, 0.48, 2.14, M["Aluminio"], VID, M["Preto"], M["FundoLoja"], M["Creme"], LUZ, porta=0.91, lados=False, interior=False)
for i, x in enumerate((39.15, 40.28)):      # laterais fechadas em marinho: a porta vira um portal, não uma cabine
    caixa(f"Portal_Lateral_{i}", x, x + 0.12, 54.61, YV + 0.06, 0.0, 2.26, "Marinho", bevel=0.01, pai=fa)
caixa("Portal_Topo", 39.15, 40.4, 54.61, YV + 0.06, 2.14, 2.26, "Marinho", bevel=0.01, pai=fa)

# ------------------------------------------------ janela de vidro transparente com um pedaço do salão atrás
jn = grupo("Janela_Vidro_Barbearia")
YJ = YF2 + 0.015                                   # plano do vidro (no meio da espessura da parede nova)
for n, a, b, z0, z1 in (("Esq", JX0, JX0 + 0.05, JZ0, JZ1), ("Dir", JX1 - 0.05, JX1, JZ0, JZ1), ("Base", JX0, JX1, JZ0, JZ0 + 0.05),
                        ("Topo", JX0, JX1, JZ1 - 0.05, JZ1), ("Meio", (JX0 + JX1) / 2 - 0.025, (JX0 + JX1) / 2 + 0.025, JZ0, JZ1)):
    caixa(f"Janela_Caixilho_{n}", a, b, YF2 - 0.01, YF2 + 0.05, z0, z1, "Aluminio", pai=jn)
for k, (a, b) in enumerate(((JX0 + 0.05, (JX0 + JX1) / 2 - 0.025), ((JX0 + JX1) / 2 + 0.025, JX1 - 0.05))):
    caixa(f"Janela_Vidro_{k}", a, b, YJ - 0.006, YJ + 0.006, JZ0 + 0.05, JZ1 - 0.05, "Vidro" if "Vidro" in M else "Branco", pai=jn).data.materials[0] = VID
caixa("Janela_Peitoril", JX0 - 0.06, JX1 + 0.06, YF2, YF2 + 0.12, JZ0 - 0.05, JZ0, "Creme", bevel=0.01, pai=jn)
# salão por dentro (entre a parede da casa, y 54,61, e a parede nova): fundo de madeira, laterais, piso, teto e luz
YB = YP + 0.03
for i, x in enumerate((JX0, JX1 - 0.02)):
    caixa(f"Salao_Janela_Lado_{i}", x, x + 0.02, YB, YF2, JZ0, JZ1, "Marinho", pai=jn)
caixa("Janela_Reveal_Base", JX0, JX1, YB, YF2, JZ0 - 0.02, JZ0, "Marinho", pai=jn)       # espessura da parede na janela
caixa("Janela_Reveal_Topo", JX0, JX1, YB, YF2, JZ1, JZ1 + 0.02, "Marinho", pai=jn)
caixa("Parede_Frente_SobrePorta", 39.15, 40.4, YF2, YF2 + 0.03, 2.26, 2.8, "Marinho", pai=pw)

# ------------------------------------------------ SALÃO de verdade (dentro do volume da casa; a face da frente da casa sai no Unity)
# Lógica de barbearia: entra-se na área de espera (sofá à esquerda de quem entra, mesinha, planta, TV); no fundo, na linha da
# porta, o expositor de produtos com o poste de barbeiro e a coroa em neon; do lado da janela, 3 bancadas de corte no fundo com
# espelho e cadeira de barbeiro virada para ele (da rua se vê as costas das cadeiras e o reflexo, como numa barbearia real).
M["Verde"] = L.mat("MAT_Barbearia_Verde", "#3f8f4a", 0.6); M["Couro"] = L.mat("MAT_Barbearia_Couro", "#b52a26", 0.3)
M["CouroPreto"] = L.mat("MAT_Barbearia_CouroPreto", "#1d1d22", 0.3); M["Cromo"] = L.mat("MAT_Barbearia_Cromo", "#d9dde2", 0.08, 1.0)
NEON = L.mat_luz("MAT_Barbearia_Neon", "#ff7a00", 2.5); PAINEL = L.mat_luz("MAT_Barbearia_PainelLuz", "#fff4e0", 5.0)
sl = grupo("Salao_Interior")
RX0, RX1, RY0, RY1, RH = 35.75, 41.55, 51.3, 54.6, 2.75
def sx(n, a, b, c, d, e, f, m, bev=0.0): return caixa(f"Salao_{n}", a, b, c, d, e, f, m, bevel=bev, pai=sl)
# piso xadrez 40 cm (vai até debaixo da porta)
T = 0.4
for i in range(15):
    for k in range(10):
        a = RX0 + i * T; c = RY0 + k * T
        if a >= RX1: continue
        sx(f"Piso_{i}_{k}", a, min(a + T, RX1), c, min(c + T, 55.05), -0.01, 0.0, "Branco" if (i + k) % 2 == 0 else "Preto")
# paredes: lambri marinho até 1,1 m, friso dourado, creme em cima (parede = reboco; resto ACM)
for n, a, b, c, d in (("Parede_Fundo", RX0, RX1, RY0 - 0.05, RY0, ), ("Parede_Esq", RX1, RX1 + 0.05, RY0, RY1), ("Parede_Dir", RX0 - 0.05, RX0, RY0, RY1)):
    sx(n + "_Lambri", a, b, c, d, 0.0, 1.1, "Marinho"); sx(n + "_Alta", a, b, c, d, 1.1, RH, "Creme")
for n, a, b, c, d in (("Friso_Fundo", RX0, RX1, RY0, RY0 + 0.02), ("Friso_Esq", RX1 - 0.02, RX1, RY0, RY1), ("Friso_Dir", RX0, RX0 + 0.02, RY0, RY1)):
    sx(n, a, b, c, d, 1.08, 1.13, "Dourado")
# parede da frente por dentro (com os vãos da janela e da porta)
for n, a, b, z0, z1 in (("Frente_A", RX0, JX0, 0.0, RH), ("Frente_B", JX0, JX1, 0.0, JZ0 - 0.02), ("Frente_C", JX0, JX1, JZ1 + 0.02, RH),
                        ("Frente_D", JX1, 39.27, 0.0, RH), ("Frente_E", 39.27, 40.28, 2.14, RH), ("Frente_F", 40.28, RX1, 0.0, RH)):
    if z0 < 1.1: sx("Parede_" + n + "_Lambri", a, b, RY1, RY1 + 0.02, z0, min(z1, 1.1), "Marinho")
    if z1 > 1.1: sx("Parede_" + n + "_Alta", a, b, RY1, RY1 + 0.02, max(z0, 1.1), z1, "Creme")
sx("Teto", RX0, RX1, RY0, RY1, RH, RH + 0.03, "Creme")
for i, x in enumerate((37.3, 40.1)):
    sx(f"Painel_Luz_{i}", x - 0.6, x + 0.6, 52.3, 53.5, RH - 0.02, RH, "Creme").data.materials[0] = PAINEL
    lz = bpy.data.lights.get(f"Salao_Luz_{i}") or bpy.data.lights.new(f"Salao_Luz_{i}", 'AREA')
    lz.size = 1.2; lz.size_y = 1.2; lz.energy = 260.0; lz.color = (1.0, 0.95, 0.88)
    lo = bpy.data.objects.new(f"Salao_Luz_{i}", lz); col.objects.link(lo); lo.parent = sl; lo.location = (x, 52.9, RH - 0.05)
# bancadas de corte (fundo, lado da janela) + cadeiras de barbeiro viradas para o espelho
for i, x in enumerate((36.55, 37.75, 38.95)):
    sx(f"Bancada_{i}_Gaveteiro", x - 0.5, x + 0.5, RY0, RY0 + 0.45, 0.1, 0.8, "Marinho", 0.01)
    sx(f"Bancada_{i}_Tampo", x - 0.53, x + 0.53, RY0, RY0 + 0.48, 0.8, 0.85, "Dourado", 0.005)
    sx(f"Bancada_{i}_Espelho_Moldura", x - 0.45, x + 0.45, RY0, RY0 + 0.03, 1.15, 2.2, "Dourado", 0.01)
    sx(f"Bancada_{i}_Espelho", x - 0.41, x + 0.41, RY0 + 0.03, RY0 + 0.035, 1.19, 2.16, "Espelho")
    for k, (dx, c, h) in enumerate(((-0.35, "Azul", 0.18), (-0.25, "Branco", 0.14), (0.3, "Vermelho", 0.12))):
        L.cilindro(f"Salao_Bancada_{i}_Produto_{k}", col, sl, 0.035, h, (x + dx, RY0 + 0.25, 0.85 + h / 2), M[c], seg=12)
    if i == 2: continue        # esta é a cadeira aprovada do corte (animação de sentar + capa gravada), posta no Unity
    cy = RY0 + 1.15           # cadeira: centro, virada para o espelho (−Y); encosto do lado da rua
    L.cilindro(f"Salao_Cadeira_{i}_Base", col, sl, 0.28, 0.04, (x, cy, 0.02), M["Cromo"], seg=24)
    L.cilindro(f"Salao_Cadeira_{i}_Coluna", col, sl, 0.06, 0.38, (x, cy, 0.23), M["Cromo"], seg=16)
    sx(f"Cadeira_{i}_Assento", x - 0.28, x + 0.28, cy - 0.27, cy + 0.25, 0.42, 0.58, "Couro", 0.04)
    sx(f"Cadeira_{i}_Encosto", x - 0.26, x + 0.26, cy + 0.2, cy + 0.32, 0.56, 1.2, "Couro", 0.04).rotation_euler = (math.radians(-10), 0, 0)
    sx(f"Cadeira_{i}_Cabeca", x - 0.13, x + 0.13, cy + 0.27, cy + 0.37, 1.22, 1.38, "CouroPreto", 0.03)
    for k, s in enumerate((-1, 1)):
        sx(f"Cadeira_{i}_Braco_{k}", x + s * 0.34 - 0.04, x + s * 0.34 + 0.04, cy - 0.22, cy + 0.2, 0.74, 0.8, "CouroPreto", 0.02)
        sx(f"Cadeira_{i}_Braco_Suporte_{k}", x + s * 0.34 - 0.015, x + s * 0.34 + 0.015, cy - 0.05, cy + 0.05, 0.56, 0.74, "Cromo")
    sx(f"Cadeira_{i}_Descanso_Pe", x - 0.2, x + 0.2, cy - 0.55, cy - 0.42, 0.16, 0.19, "Cromo", 0.01)
    sx(f"Cadeira_{i}_Descanso_Haste", x - 0.02, x + 0.02, cy - 0.45, cy - 0.25, 0.18, 0.44, "Cromo")
# fundo na linha da porta: expositor de produtos, poste de barbeiro e coroa em neon
sx("Expositor_Movel", 39.62, 41.35, RY0, RY0 + 0.4, 0.05, 0.9, "Marinho", 0.01)
sx("Expositor_Tampo", 39.6, 41.38, RY0, RY0 + 0.42, 0.9, 0.94, "Dourado", 0.005)
for k, z in enumerate((1.25, 1.6)):
    sx(f"Expositor_Prateleira_{k}", 39.65, 41.3, RY0, RY0 + 0.25, z, z + 0.03, "Madeira", 0.005)
    for q in range(7):
        L.cilindro(f"Salao_Expositor_Pote_{k}_{q}", col, sl, 0.04, 0.12, (39.8 + q * 0.24, RY0 + 0.13, z + 0.09), M[("Azul", "Branco", "Vermelho", "Dourado", "Preto")[(q + k) % 5]], seg=12)
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
neon = frente(L.poligono("Salao_Neon_Coroa", col, sl, [(px * 0.9, pz * 0.9) for px, pz in coroa], 0.03, (40.0, RY0 + 0.01, 2.0), NEON, bevel=0.005))
sx("Neon_Placa_Fundo", 39.5, 40.5, RY0, RY0 + 0.012, 1.9, 2.5, "Marinho")
L.cilindro("Salao_Poste_Barbeiro_Vidro", col, sl, 0.07, 0.6, (40.95, RY0 + 0.12, 2.15), M["Branco"], seg=16)
for k in range(4):
    sx(f"Poste_Barbeiro_Listra_{k}", 40.88, 41.02, RY0 + 0.045, RY0 + 0.195, 1.9 + k * 0.14, 1.95 + k * 0.14, "Vermelho" if k % 2 == 0 else "Azul").rotation_euler = (0, math.radians(-25), 0)
for k, z in enumerate((1.82, 2.48)):
    L.cilindro(f"Salao_Poste_Barbeiro_Tampa_{k}", col, sl, 0.085, 0.06, (40.95, RY0 + 0.12, z), M["Dourado"], seg=16)
# área de espera (entrando, à esquerda): sofá de couro preto, mesinha, planta, TV
sx("Sofa_Assento", 40.95, 41.5, 52.55, 54.15, 0.22, 0.45, "CouroPreto", 0.05)
sx("Sofa_Encosto", 41.32, 41.52, 52.55, 54.15, 0.45, 0.92, "CouroPreto", 0.05)
for k, y in enumerate((52.5, 54.1)):
    sx(f"Sofa_Braco_{k}", 40.95, 41.52, y, y + 0.12, 0.22, 0.62, "CouroPreto", 0.04)
for k, (a, b) in enumerate(((40.98, 41.08), (41.37, 41.47))):
    for q, (c, d) in enumerate(((52.6, 52.7), (54.0, 54.1))):
        sx(f"Sofa_Pe_{k}_{q}", a, b, c, d, 0.0, 0.22, "Cromo")
L.cilindro("Salao_Mesinha_Tampo", col, sl, 0.3, 0.03, (40.45, 53.35, 0.45), M["Preto"], seg=24)
L.cilindro("Salao_Mesinha_Pe", col, sl, 0.04, 0.44, (40.45, 53.35, 0.22), M["Dourado"], seg=12)
L.cilindro("Salao_Mesinha_Base", col, sl, 0.18, 0.02, (40.45, 53.35, 0.01), M["Dourado"], seg=20)
L.cilindro("Salao_Vaso", col, sl, 0.18, 0.45, (41.25, 54.4, 0.225), M["Marinho"], seg=16)
for k, (dx, dy, dz, r) in enumerate(((0, 0, 0.75, 0.26), (0.1, -0.08, 0.95, 0.18), (-0.09, 0.06, 0.9, 0.2))):
    bmq = __import__("bmesh").new(); __import__("bmesh").ops.create_icosphere(bmq, subdivisions=2, radius=r)
    me = bpy.data.meshes.new(f"Salao_Planta_{k}"); bmq.to_mesh(me); bmq.free()
    pl = L.ligar(bpy.data.objects.new(f"Salao_Planta_{k}", me), col, sl, M["Verde"]); pl.location = (41.25 + dx, 54.4 + dy, dz)
sx("TV_Tela", 41.5, 41.54, 52.85, 53.95, 1.45, 2.07, "Preto", 0.01)


for _o in bpy.data.objects:             # porta antiga só em arame no contexto (no Unity ela some atrás da vitrine)
    if _o.name.endswith(("_PortaAco", "G124_Porta", "_Viga", "_Sacada", "_PlacaAntiga_SAI", "_Vidro_Alto", "_Porta", "_Vidros", "_Marquise", "_PortaSacada", "_Parede_Baixa", "G121_Parede", "G122_Parede")): _o.hide_set(True); _o.hide_render = True   # sai no Unity também
# ------------------------------------------------ calçada: cavalete de lousa com os serviços
cv = grupo("Cavalete_Servicos")
CX, CY = 38.0, 56.0
for i, s in enumerate((-1, 1)):
    caixa(f"Cavalete_Quadro_{i}", CX - 0.33, CX + 0.33, CY - 0.02, CY + 0.02, 0.05, 1.05, "Madeira", bevel=0.012, pai=cv, rot=(s * math.radians(12), 0, 0)).location.y = CY + s * 0.1
lousa = caixa("Cavalete_Lousa", CX - 0.28, CX + 0.28, CY - 0.005, CY + 0.005, 0.12, 0.98, "Lousa", pai=cv, rot=(math.radians(12), 0, 0)); lousa.location.y = CY + 0.122
pl = L.vazio("Cavalete_Letreiro", col, cv, (CX, CY + 0.122, 0.55)); pl.rotation_euler = (math.radians(12), 0, 0)
for i, (txt, z, tam, m) in enumerate((("CORTE", 0.82, 0.11, "Creme"), ("BARBA", 0.64, 0.11, "Laranja"), ("PEZINHO", 0.46, 0.08, "Creme"), ("NO CAPRICHO", 0.28, 0.075, "Dourado"))):
    L.texto(f"Cavalete_Txt_{i}", col, pl, txt, "PermanentMarker-Regular", tam, 0.0, (0, 0.007, z - 0.55), M[m], bevel=0.0, rot=(0, 0, math.pi), res=2)
    d = bpy.data.objects[f"Cavalete_Txt_{i}"].modifiers.new("Reduz", 'DECIMATE'); d.ratio = 0.5     # giz pintado: só a face

# ------------------------------------------------ prefab da loja: placa + fachada, pivô no pé da fachada (x 38,75, z 54,61 do Unity)
pf = L.vazio("PF_Shop_BarbeariaDaQuebrada", L.colecao("PF_Shop_BarbeariaDaQuebrada"))
pf.location = (38.75, 54.61, 0.0)
bpy.context.view_layer.update()
for filho in (bpy.data.objects.get("SIGN_BarbeariaDaQuebrada"), fa):
    if filho is None: continue
    filho.parent = pf; filho.matrix_parent_inverse = pf.matrix_world.inverted()
bpy.context.view_layer.update()
print("fachada pronta:", len(col.all_objects), "objetos, triângulos:", L.triangulos(col))
