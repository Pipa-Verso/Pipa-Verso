# FACADE_ReeloPipas — a fachada da Casa_G121 repete a identidade da placa (guia, seção 06: azul céu, pipa,
# marquise leve e colorida de céu/vento, vitrine com pipas, linhas e carretéis). Coordenadas = Unity (X=x, Y=z, Z=y):
# parede em y 55,0 (x 20..30), porta de aço x 22,2..29,8 (z 0..2,7), viga 2,7..3,2, marquise x 21..29 até y 56,5 a 2,35 m,
# porta x 20,5..21,71. Tudo fica como filho de PF_Shop_ReeloPipas (junto com SIGN_ReeloPipas).
import bpy, math, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)
from mathutils import Vector

M = {k: L.mat("MAT_ReeloPipas_" + k, v, *a) for k, (v, *a) in {
    "Ceu": ("#3fa9ee", 0.8), "CeuParede": ("#62bdf3", 0.9), "CeuClaro": ("#9fdcff", 0.8), "Laranja": ("#ff8a1f", 0.7),
    "Amarelo": ("#ffc93c", 0.7), "Marinho": ("#1d2b57", 0.7), "Branco": ("#ffffff", 0.8), "Vermelho": ("#e8432e", 0.7),
    "Azul": ("#2f6fe0", 0.7), "Verde": ("#56c04a", 0.85), "Madeira": ("#d9a86c", 0.85), "MadeiraEsc": ("#a8743e", 0.85),
    "Linha": ("#f4f1ea", 0.9), "Metal": ("#9aa3ad", 0.35, 0.8)}.items()}

col = L.colecao("FACADE_ReeloPipas"); L.limpar_colecao(col)
for n in ("PF_Shop_ReeloPipas",):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
# a fachada é montada com os grupos na origem do mundo (coordenadas do Unity valem direto); no fim tudo vai para o prefab
fa = L.vazio("FACADE_ReeloPipas", col)
def caixa(n, x0, x1, y0, y1, z0, z1, m, bevel=0.0, pai=None, rot=(0, 0, 0)):
    o = L.caixa_bevel(n, col, pai or fa, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), M[m], bevel=bevel, seg=1, rot=rot)
    return o
def grupo(n):
    return L.vazio(n, col, fa)

# ------------------------------------------------ parede pintada de azul céu (onde aparece: acima da viga e nas laterais)
pw = grupo("Pintura_Parede")
caixa("Parede_Alta", 20.0, 30.0, 55.0, 55.025, 2.28, 5.6, "CeuParede", pai=pw)      # cobre onde era a viga (sai no Unity)
caixa("Parede_Lateral_Esq", 20.0, 22.2, 55.0, 55.03, 0.0, 3.2, "CeuParede", pai=pw)      # fecha o vão da antiga porta de casa (sai no Unity)
caixa("Parede_Lateral_Dir", 29.8, 30.0, 55.0, 55.025, 0.0, 3.2, "CeuParede", pai=pw)
caixa("Rodape_Laranja_Esq", 19.98, 22.22, 55.0, 55.045, 0.0, 0.4, "Laranja", pai=pw)
caixa("Faixa_Topo_Amarela", 20.0, 30.0, 55.0, 55.04, 5.42, 5.6, "Amarelo", pai=pw)
# vento e nuvens pintados em relevo baixo nos cantos da parede alta (fora da placa, que vai de x 23,7 a 28,3)
for i, pts in enumerate(([(20.3, 4.3), (21.0, 4.6), (21.9, 4.45), (22.9, 4.75)], [(20.4, 3.75), (21.3, 3.95), (22.4, 3.8)],
                         [(28.7, 4.9), (29.2, 4.6), (29.8, 4.75)], [(28.6, 3.7), (29.2, 3.95), (29.85, 3.8)])):
    o = L.curva_tubo(f"Vento_Parede_{i}", col, pw, [Vector((x, 55.035, z)) for x, z in pts], 0.022, M["Branco"])
for i, (cx, cz, rx, rz) in enumerate(((21.4, 5.05, 0.42, 0.16), (21.85, 5.12, 0.28, 0.14), (29.2, 4.25, 0.32, 0.12))):
    pts = [(cx + rx * math.cos(2 * math.pi * k / 18), cz + rz * math.sin(2 * math.pi * k / 18)) for k in range(18)]
    n = L.poligono(f"Nuvem_Parede_{i}", col, pw, pts, 0.02, (0, 55.025, 0), M["Branco"], bevel=0.006); n.rotation_euler = (0, 0, math.radians(180)); n.location = (2 * cx, 55.025, 0)
    n.data.transform(__import__("mathutils").Matrix.Identity(4))

# ------------------------------------------------ marquise leve e colorida: frente laranja com pipinhas amarelas + bandeirinhas
mq = grupo("Marquise")
caixa("Marquise_Laje", 21.98, 30.02, 55.035, 56.46, 2.3, 2.4, "Laranja", bevel=0.01, pai=mq)      # laje da marquise em ACM (a original sai no Unity)
caixa("Marquise_Frente", 22.0, 30.0, 56.45, 56.56, 2.2, 2.46, "Laranja", bevel=0.02, pai=mq)
for i in range(10):
    x = 22.4 + i * 0.8
    L.poligono(f"Marquise_Pipinha_{i}", col, mq, [(0, 0.1), (0.075, 0.0), (0, -0.1), (-0.075, 0.0)], 0.015, (x, 56.56, 2.33), M["Amarelo" if i % 2 == 0 else "Branco"], bevel=0.003).rotation_euler = (0, 0, math.radians(180))
cores = ["Azul", "Amarelo", "Vermelho", "Verde", "Laranja"]
for i in range(19):
    x = 22.2 + i * 0.42
    L.poligono(f"Bandeirinha_{i}", col, mq, [(-0.15, 0.0), (0.15, 0.0), (0.0, -0.24)], 0.008, (x, 56.53, 2.2), M[cores[i % 5]], bevel=0.0).rotation_euler = (0, 0, math.radians(180))

# ------------------------------------------------ vitrine de vidro transparente no lugar da porta de aço, com a loja por dentro
VID = L.mat_vidro("MAT_ReeloPipas_Vidro"); LUZ = L.mat_luz("MAT_ReeloPipas_Luz")
M["Aluminio"] = L.mat("MAT_ReeloPipas_Aluminio", "#c9ced3", 0.3, 0.9); M["Piso"] = L.mat("MAT_ReeloPipas_Piso", "#d8cfc0", 0.5)
M["Fundo"] = L.mat("MAT_ReeloPipas_FundoLoja", "#bfe6fb", 0.85)
vt, YF, YV = L.vitrine("Vitrine_Vidro_Pipas", col, fa, 22.2, 29.8, 55.0, 0.1, 2.28, M["Aluminio"], VID, M["Piso"], M["Fundo"], M["Branco"], LUZ, porta=1.7, lados=False, interior=False)

# ------------------------------------------------ a LOJA por dentro (vê-se pelo vidro e pela porta)
# Lógica de loja de pipas: painel de madeira cheio de pipas na parede da esquerda de quem entra, estante de carretéis e linhas
# na da direita, ilha no meio com carretéis, no fundo a pipa grande da marca com a coroa e o caixa no canto (não na cara da
# porta); pipas penduradas no teto com rabiola.
lj = grupo("Loja_Interior")
RX0, RX1, RY0, RY1, RH = 20.2, 29.8, 51.2, 54.97, 3.0
def lx(n, a, b, c, d, e, f, m, bev=0.0): return caixa(f"Loja_{n}", a, b, c, d, e, f, m, bevel=bev, pai=lj)
lx("Piso", RX0, RX1, RY0, 55.1, -0.01, 0.0, "Piso")
for n, a, b, c, d in (("Fundo", RX0, RX1, RY0 - 0.05, RY0), ("Esq", RX1, RX1 + 0.05, RY0, RY1), ("Dir", RX0 - 0.05, RX0, RY0, RY1)):
    lx("Parede_" + n, a, b, c, d, 0.0, RH, "CeuParede")
lx("Parede_Frente_A", RX0, 22.2, RY1, RY1 + 0.02, 0.0, RH, "CeuParede")
lx("Parede_Frente_B", 22.2, RX1, RY1, RY1 + 0.02, 2.28, RH, "CeuParede")
for n, a, b, c, d in (("Fundo", RX0, RX1, RY0, RY0 + 0.012), ("Esq", RX1 - 0.012, RX1, RY0, RY1), ("Dir", RX0, RX0 + 0.012, RY0, RY1)):
    lx("Rodape_" + n, a, b, c, d, 0.0, 0.12, "Laranja"); lx("Faixa_" + n, a, b, c, d, 1.0, 1.06, "Amarelo")
lx("Teto", RX0, RX1, RY0, RY1 + 0.02, RH, RH + 0.03, "Branco")
for i, x in enumerate((22.6, 25.6, 28.4)):
    lx(f"Painel_Luz_{i}", x - 0.6, x + 0.6, 52.4, 53.6, RH - 0.02, RH, "Branco").data.materials[0] = LUZ
    lz = bpy.data.lights.get(f"Loja_Pipas_Luz_{i}") or bpy.data.lights.new(f"Loja_Pipas_Luz_{i}", 'AREA')
    lz.size = 1.2; lz.size_y = 1.2; lz.energy = 300.0; lz.color = (1.0, 0.96, 0.9)
    lo = bpy.data.objects.new(f"Loja_Pipas_Luz_{i}", lz); col.objects.link(lo); lo.parent = lj; lo.location = (x, 53.0, RH - 0.05)
CORES = [("Vermelho", "Amarelo"), ("Azul", "Laranja"), ("Verde", "Amarelo"), ("Laranja", "Azul"), ("Amarelo", "Vermelho")]
# parede da esquerda: painel de madeira com 3×5 pipas
lx("Painel_Pipas", RX1 - 0.03, RX1, 51.7, 54.45, 0.95, 2.65, "Madeira", 0.01)
for r, z in enumerate((1.3, 1.82, 2.34)):
    for c in range(5):
        c1, c2 = CORES[(r + c) % 5]
        L.pipa_losango(f"Loja_Pipa_Parede_{r}_{c}", col, lj, (RX1 - 0.035, 51.98 + c * 0.55, z), 0.17, M[c1], M[c2], rot=(0, 0, math.radians(-90)))
# parede da direita: estante de carretéis e rolos de linha
lx("Estante_Fundo", RX0, RX0 + 0.02, 52.35, 54.5, 0.0, 2.1, "Laranja")
for k, z in enumerate((0.3, 0.8, 1.3, 1.8)):
    lx(f"Estante_Prateleira_{k}", RX0, RX0 + 0.4, 52.35, 54.5, z, z + 0.03, "Madeira", 0.005)
for k, y in enumerate((52.35, 54.47)):
    lx(f"Estante_Lateral_{k}", RX0, RX0 + 0.4, y, y + 0.03, 0.0, 2.1, "Madeira", 0.005)
for k, z in enumerate((0.8, 1.3, 1.8)):
    for q in range(6):
        y = 52.55 + q * 0.33
        L.cilindro(f"Loja_Carretel_{k}_{q}", col, lj, 0.08, 0.13, (RX0 + 0.2, y, z + 0.03 + 0.08), M["Linha"], seg=14)
        for a, dz in enumerate((-0.07, 0.07)):
            L.cilindro(f"Loja_Carretel_{k}_{q}_aba{a}", col, lj, 0.1, 0.015, (RX0 + 0.2, y, z + 0.03 + 0.08 + dz), M[CORES[(k + q) % 5][a]], seg=14)
for q in range(8):
    L.cilindro(f"Loja_Rolo_{q}", col, lj, 0.07, 0.16, (RX0 + 0.2, 52.55 + q * 0.25, 0.33 + 0.07), M[("Branco", "Vermelho", "Amarelo", "Azul")[q % 4]], rot=(0, math.radians(90), 0), seg=12)
# fundo: pipa grande da marca, coroa e nuvens; caixa no canto direito do fundo
L.pipa_losango("Loja_Pipa_Logo", col, lj, (26.0, RY0 + 0.02, 1.75), 0.5, M["Vermelho"], M["Amarelo"], rot=(0, 0, math.pi), m_linha=M["Branco"])
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
L.poligono("Loja_Coroa_Fundo", col, lj, [(px * 0.7, pz * 0.7) for px, pz in coroa], 0.03, (26.0, RY0 + 0.02, 2.5), M["Amarelo"], bevel=0.004).rotation_euler = (0, 0, math.pi)
for i, (cx_, cz, rx, rz) in enumerate(((23.3, 2.3, 0.45, 0.16), (28.6, 2.45, 0.38, 0.14), (24.2, 1.4, 0.3, 0.11))):
    L.poligono(f"Loja_Nuvem_{i}", col, lj, [(rx * math.cos(2 * math.pi * k / 16), rz * math.sin(2 * math.pi * k / 16)) for k in range(16)], 0.015, (cx_, RY0 + 0.02, cz), M["Branco"], bevel=0.004).rotation_euler = (0, 0, math.pi)
lx("Caixa_Balcao", 20.75, 22.65, 51.45, 52.05, 0.0, 1.0, "Laranja", 0.01)
lx("Caixa_Tampo", 20.7, 22.7, 51.42, 52.08, 1.0, 1.05, "Madeira", 0.005)
lx("Caixa_Registradora", 21.5, 21.9, 51.6, 51.9, 1.05, 1.2, "Marinho", 0.01)
# ilha no meio (a 1,7 m da porta, fora do eixo de passagem não: o corredor fica dos dois lados)
lx("Ilha_Base", 25.35, 26.65, 52.6, 53.3, 0.0, 0.75, "Laranja", 0.01)
lx("Ilha_Tampo", 25.3, 26.7, 52.55, 53.35, 0.75, 0.8, "Madeira", 0.005)
for q in range(5):
    x = 25.5 + q * 0.25
    L.cilindro(f"Loja_Ilha_Carretel_{q}", col, lj, 0.08, 0.13, (x, 52.95, 0.8 + 0.08), M["Linha"], seg=14)
    for a, dz in enumerate((-0.07, 0.07)):
        L.cilindro(f"Loja_Ilha_Carretel_{q}_aba{a}", col, lj, 0.1, 0.015, (x, 52.95, 0.88 + dz), M[CORES[q % 5][a]], seg=14)
# pipas penduradas no teto (viradas para a rua), cada uma no seu fio
for i, (x, y, z, s) in enumerate(((22.9, 53.7, 2.35, 0.24), (24.3, 52.4, 2.45, 0.2), (27.7, 53.8, 2.3, 0.26), (28.9, 52.5, 2.5, 0.2), (26.0, 51.95, 2.6, 0.18))):
    c1, c2 = CORES[i % 5]
    L.pipa_losango(f"Loja_Pipa_Teto_{i}", col, lj, (x, y, z), s, M[c1], M[c2], rot=(0, 0, math.pi), m_linha=M["Branco"])
    L.curva_tubo(f"Loja_Pipa_Teto_{i}_Fio", col, lj, [Vector((x, y, z + s * 1.3)), Vector((x, y, RH))], 0.003, M["Linha"], res=1)

for _o in bpy.data.objects:             # porta antiga só em arame no contexto (no Unity ela some atrás da vitrine)
    if _o.name.endswith(("_PortaAco", "G124_Porta", "_Viga", "_Sacada", "_PlacaAntiga_SAI", "_Vidro_Alto", "_Porta", "_Vidros", "_Marquise", "_PortaSacada", "G121_Parede", "G122_Parede")): _o.hide_set(True); _o.hide_render = True   # sai no Unity também


# ------------------------------------------------ vitrine na calçada: expositor com pipas penduradas, carretéis e linhas
ex = grupo("Expositor_Pipas")
X0, X1, Y = 28.95, 30.15, 56.2
for i, x in enumerate((X0, X1)):
    caixa(f"Expositor_Poste_{i}", x - 0.04, x + 0.04, Y - 0.04, Y + 0.04, 0.0, 2.0, "MadeiraEsc", bevel=0.01, pai=ex)
    caixa(f"Expositor_Pe_{i}", x - 0.05, x + 0.05, Y - 0.3, Y + 0.3, 0.0, 0.05, "MadeiraEsc", bevel=0.01, pai=ex)
caixa("Expositor_Travessa", X0 - 0.04, X1 + 0.04, Y - 0.035, Y + 0.035, 1.92, 1.99, "MadeiraEsc", bevel=0.01, pai=ex)
caixa("Expositor_Prateleira", X0, X1, Y - 0.2, Y + 0.12, 0.85, 0.9, "Madeira", bevel=0.01, pai=ex)
for i, (x, c1, c2) in enumerate(((29.2, "Vermelho", "Amarelo"), (29.55, "Azul", "Laranja"), (29.9, "Verde", "Amarelo"))):
    cz = 1.55 - (i % 2) * 0.12
    L.curva_tubo(f"Expositor_Fio_{i}", col, ex, [Vector((x, Y, 1.92)), Vector((x, Y, cz + 0.2))], 0.004, M["Linha"])
    for j, (tri, c) in enumerate((([(0, 0.2), (-0.15, 0), (0, 0)], c1), ([(0, 0.2), (0, 0), (0.15, 0)], c2), ([(-0.15, 0), (0, -0.22), (0, 0)], c2), ([(0, 0), (0, -0.22), (0.15, 0)], c1))):
        o = L.poligono(f"Expositor_Pipa_{i}_{j}", col, ex, tri, 0.015, (x, Y - 0.05, cz), M[c], bevel=0.0); o.rotation_euler = (0, 0, math.radians(180))
for i, x in enumerate((29.15, 29.55, 29.95)):
    L.cilindro(f"Expositor_Carretel_{i}", col, ex, 0.1, 0.16, (x, Y - 0.04, 0.98), M["Linha"], seg=16)
    for k, dz in enumerate((-0.085, 0.085)):
        L.cilindro(f"Expositor_Carretel_{i}_aba{k}", col, ex, 0.13, 0.02, (x, Y - 0.04, 0.98 + dz), M["Laranja" if i != 1 else "Azul"], seg=16)
# ------------------------------------------------ prefab da loja: placa + fachada, pivô no pé da fachada (x 25, z 55 do Unity)
pf = L.vazio("PF_Shop_ReeloPipas", L.colecao("PF_Shop_ReeloPipas"))
pf.location = (25.0, 55.0, 0.0)
bpy.context.view_layer.update()
for filho in (bpy.data.objects.get("SIGN_ReeloPipas"), fa):
    if filho is None: continue
    filho.parent = pf; filho.matrix_parent_inverse = pf.matrix_world.inverted()
bpy.context.view_layer.update()
print("fachada pronta:", len(col.all_objects), "objetos, triângulos:", L.triangulos(col))
