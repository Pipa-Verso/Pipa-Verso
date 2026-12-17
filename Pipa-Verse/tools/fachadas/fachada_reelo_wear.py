# FACADE_ReeloWear — a fachada da Casa_G122 repete a identidade da placa (guia, seção 06: amarelo + turquesa,
# coroa/camiseta, marquise urbana e streetwear, vitrine com roupas, bonés e acessórios). Coordenadas = Unity
# (X=x, Y=z, Z=y): parede y 55,0 (x 9..19), porta de aço x 11,2..18,8 (0..2,7), viga 2,7..3,2, marquise x 10..18
# até y 56,5 a 2,35 m, sacada x 14,72..16,62 (2,8..3,83, sai 0,95), porta x 9,5..10,71.
import bpy, math, sys, importlib, random
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)
from mathutils import Vector, Matrix

M = {k: L.mat("MAT_ReeloWear_" + k, v, *a) for k, (v, *a) in {
    "Amarelo": ("#ffc12e", 0.75), "AmareloParede": ("#ffcb45", 0.9), "AmareloEsc": ("#f2a516", 0.75), "Turquesa": ("#1fa6a0", 0.75),
    "TurquesaEsc": ("#137a76", 0.75), "Creme": ("#f6e7c8", 0.8), "Laranja": ("#ff8c1a", 0.7), "Escuro": ("#1d1f2b", 0.7),
    "Madeira": ("#c88a4d", 0.85), "MetalEsc": ("#3b3f46", 0.4, 0.8)}.items()}

col = L.colecao("FACADE_ReeloWear"); L.limpar_colecao(col)
o = bpy.data.objects.get("PF_Shop_ReeloWear")
if o: bpy.data.objects.remove(o, do_unlink=True)
fa = L.vazio("FACADE_ReeloWear", col)
def caixa(n, x0, x1, y0, y1, z0, z1, m, bevel=0.0, pai=None, rot=(0, 0, 0)):
    return L.caixa_bevel(n, col, pai or fa, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), M[m], bevel=bevel, seg=1, rot=rot)
def grupo(n): return L.vazio(n, col, fa)
def frente(o): o.rotation_euler = (0, 0, math.radians(180)); return o     # polígono com a frente para a rua (+Y)
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
def mancha(r, n=9, s=0):
    rnd = random.Random(s); return [(r * (0.7 + 0.5 * rnd.random()) * math.cos(2 * math.pi * k / n), r * (0.7 + 0.5 * rnd.random()) * math.sin(2 * math.pi * k / n)) for k in range(n)]

# ------------------------------------------------ parede amarela com faixas turquesa, respingos e coroas de grafite
pw = grupo("Pintura_Parede")
caixa("Parede_Alta", 9.0, 19.0, 55.0, 55.025, 2.28, 5.6, "AmareloParede", pai=pw)      # cobre onde era a viga (sai no Unity)
caixa("Parede_Lateral_Esq", 9.0, 11.2, 55.0, 55.03, 0.0, 3.2, "AmareloParede", pai=pw)      # fecha o vão da antiga porta de casa (sai no Unity)
caixa("Parede_Lateral_Dir", 18.8, 19.0, 55.0, 55.025, 0.0, 3.2, "AmareloParede", pai=pw)
caixa("Faixa_Turquesa_Topo", 9.0, 19.0, 55.0, 55.04, 5.25, 5.6, "Turquesa", pai=pw)
caixa("Faixa_Turquesa_Fina", 9.0, 19.0, 55.0, 55.035, 5.12, 5.18, "TurquesaEsc", pai=pw)
caixa("Rodape_Turquesa_Esq", 8.98, 11.22, 55.0, 55.045, 0.0, 0.4, "Turquesa", pai=pw)
for i, (x, z, r, c) in enumerate(((16.9, 4.6, 0.22, "Turquesa"), (17.6, 4.1, 0.14, "Creme"), (18.4, 4.75, 0.16, "Turquesa"), (17.2, 3.55, 0.1, "Laranja"), (14.4, 5.0, 0.1, "Turquesa"))):
    frente(L.poligono(f"Respingo_Parede_{i}", col, pw, mancha(r, s=i + 10), 0.012, (x, 55.025, z), M[c], bevel=0.003))
for i, (x, z, s, c) in enumerate(((17.8, 4.45, 0.55, "Escuro"), (16.95, 3.75, 0.35, "Turquesa"))):
    frente(L.poligono(f"Coroa_Grafite_Parede_{i}", col, pw, [(px * s, pz * s) for px, pz in coroa], 0.014, (x, 55.025, z), M[c], bevel=0.003))
# escorridos de tinta embaixo da faixa turquesa
for i, x in enumerate((9.6, 10.4, 13.0, 16.4, 17.9, 18.6)):
    caixa(f"Escorrido_{i}", x - 0.025, x + 0.025, 55.0, 55.038, 5.25 - (0.18 + 0.12 * (i % 3)), 5.25, "Turquesa", pai=pw)

# ------------------------------------------------ marquise urbana: frente turquesa com coroas amarelas e faixa escura
mq = grupo("Marquise")
caixa("Marquise_Laje", 10.98, 19.02, 55.035, 56.46, 2.3, 2.4, "Turquesa", bevel=0.01, pai=mq)      # laje da marquise em ACM (a original sai no Unity)
caixa("Marquise_Frente", 11.0, 19.0, 56.45, 56.56, 2.18, 2.46, "Turquesa", bevel=0.02, pai=mq)
caixa("Marquise_Faixa_Escura", 11.0, 19.0, 56.56, 56.575, 2.18, 2.23, "Escuro", pai=mq)
for i in range(7):
    frente(L.poligono(f"Marquise_Coroa_{i}", col, mq, [(px * 0.2, pz * 0.2) for px, pz in coroa], 0.015, (11.6 + i * 1.13, 56.56, 2.25), M["Amarelo"], bevel=0.003))

# ------------------------------------------------ vitrine de vidro transparente no lugar da porta de aço, com a loja por dentro
VID = L.mat_vidro("MAT_ReeloWear_Vidro"); LUZ = L.mat_luz("MAT_ReeloWear_Luz")
M["Aluminio"] = L.mat("MAT_ReeloWear_Aluminio", "#c9ced3", 0.3, 0.9); M["Piso"] = L.mat("MAT_ReeloWear_Piso", "#cfc8bd", 0.5)
M["Fundo"] = L.mat("MAT_ReeloWear_FundoLoja", "#f4e3b5", 0.85)
vt, YF, YV = L.vitrine("Vitrine_Vidro_Wear", col, fa, 11.2, 18.8, 55.0, 0.1, 2.28, M["Aluminio"], VID, M["Piso"], M["Fundo"], M["Creme"], LUZ, porta=1.7, lados=False, interior=False)

# ------------------------------------------------ a LOJA por dentro (vê-se pelo vidro e pela porta)
# Lógica de loja de streetwear: araras nas duas paredes com camisetas e moletons (de frente, inclinadas para a entrada) e
# prateleiras de dobradas embaixo; no fundo, parede grafite com o mural de bonés e a coroa em neon na linha da porta; provador
# com cortina num canto e caixa no outro; mesas de dobradas dos lados do corredor; piso de cimento queimado; trilho de luz.
M["Cinza"] = L.mat("MAT_ReeloWear_Cimento", "#8d9196", 0.4); M["Grafite"] = L.mat("MAT_ReeloWear_Grafite", "#2b2e35", 0.6)
NEON = L.mat_luz("MAT_ReeloWear_Neon", "#ffb000", 2.5)
lj = grupo("Loja_Interior")
RX0, RX1, RY0, RY1, RH = 9.2, 18.8, 51.2, 54.97, 2.6
def lx(n, a, b, c, d, e, f, m, bev=0.0): return caixa(f"Loja_{n}", a, b, c, d, e, f, m, bevel=bev, pai=lj)
lx("Piso", RX0, RX1, RY0, 55.1, -0.01, 0.0, "Cinza")
lx("Parede_Fundo", RX0, RX1, RY0 - 0.05, RY0, 0.0, RH, "Grafite")
for n, a, b in (("Esq", RX1, RX1 + 0.05), ("Dir", RX0 - 0.05, RX0)):
    lx("Parede_" + n + "_Lambri", a, b, RY0, RY1, 0.0, 0.9, "Turquesa"); lx("Parede_" + n + "_Alta", a, b, RY0, RY1, 0.9, RH, "AmareloParede")
lx("Parede_Frente_A", RX0, 11.2, RY1, RY1 + 0.02, 0.0, RH, "AmareloParede")
lx("Parede_Frente_B", 11.2, RX1, RY1, RY1 + 0.02, 2.28, RH, "AmareloParede")
lx("Teto", RX0, RX1, RY0, RY1 + 0.02, RH, RH + 0.03, "Escuro")
for i, x in enumerate((12.0, 15.0, 18.0)):
    lx(f"Trilho_{i}", x - 0.02, x + 0.02, 51.6, 54.6, RH - 0.05, RH, "MetalEsc")
    for k in range(4):
        L.cilindro(f"Loja_Spot_{i}_{k}", col, lj, 0.04, 0.12, (x, 51.9 + k * 0.85, RH - 0.11), LUZ, seg=10)
    lz = bpy.data.lights.get(f"Loja_Wear_Luz_{i}") or bpy.data.lights.new(f"Loja_Wear_Luz_{i}", 'AREA')
    lz.size = 0.4; lz.size_y = 3.0; lz.energy = 260.0; lz.color = (1.0, 0.95, 0.88)
    lo = bpy.data.objects.new(f"Loja_Wear_Luz_{i}", lz); col.objects.link(lo); lo.parent = lj; lo.location = (x, 53.1, RH - 0.15)
ROUPAS = [("Camiseta", "Creme", "Turquesa"), ("Moletom", "Escuro", "MetalEsc"), ("Camiseta", "Turquesa", "TurquesaEsc"), ("Camiseta", "AmareloEsc", "Laranja"), ("Moletom", "Turquesa", "TurquesaEsc"), ("Camiseta", "Escuro", "Amarelo")]
# araras nas paredes laterais (face-out inclinadas 65° para a entrada) + prateleira de dobradas embaixo
for lado, (xw, sinal) in enumerate(((RX1, -1), (RX0, 1))):
    xb = xw + sinal * 0.32
    lx(f"Arara_Barra_{lado}", min(xw, xb) , max(xw, xb), 51.75, 51.77, 1.74, 1.77, "MetalEsc")
    L.cilindro(f"Loja_Arara_Barra_Long_{lado}", col, lj, 0.014, 2.6, (xb, 53.05, 1.76), M["MetalEsc"], rot=(math.radians(90), 0, 0), seg=8)
    for k, y in enumerate((51.76, 54.34)):
        lx(f"Arara_Suporte_{lado}_{k}", min(xw, xb), max(xw, xb), y - 0.01, y + 0.01, 1.73, 1.78, "MetalEsc")
    for q in range(0):   # (as roupas das araras laterais são as roupas Genies, postas no Unity)
        tipo, c, d = ROUPAS[(q + lado * 3) % len(ROUPAS)]; y = 52.0 + q * 0.42
        rz = math.radians(sinal * 115)          # de frente para o meio da loja, inclinada 25° para a entrada
        if tipo == "Moletom":
            L.moletom(f"Loja_Moletom_{lado}_{q}", col, lj, (xb, y, 1.7), M[c], M[d], M["Amarelo"], esc=0.95, rot=(0, 0, rz))
        else:
            L.camiseta(f"Loja_Camiseta_{lado}_{q}", col, lj, (xb, y, 1.7), M[c], M[d], esc=0.95, rot=(0, 0, rz))
    xs = xw + sinal * 0.38
    lx(f"Prateleira_Dobradas_{lado}", min(xw, xs), max(xw, xs), 51.75, 54.35, 0.42, 0.46, "Madeira", 0.005)
    for q in range(6):
        y = 51.95 + q * 0.42
        for h in range(4):
            lx(f"Dobrada_Parede_{lado}_{q}_{h}", min(xw, xs) + 0.04, max(xw, xs) - 0.04, y - 0.15, y + 0.15, 0.46 + h * 0.035, 0.49 + h * 0.035, ("Creme", "Turquesa", "AmareloEsc", "Escuro")[(q + h) % 4], 0.006)
# fundo: mural de bonés 6×3 e coroa em neon na linha da porta
for r, z in enumerate((1.0, 1.38, 1.76)):
    for c in range(6):
        x = 13.5 + c * 0.42
        lx(f"Bone_Pino_{r}_{c}", x - 0.01, x + 0.01, RY0, RY0 + 0.1, z - 0.01, z + 0.01, "MetalEsc")
        cp, ab = (("Escuro", "Turquesa"), ("Turquesa", "Amarelo"), ("Amarelo", "Escuro"), ("Creme", "Turquesa"))[(r + c) % 4]
        if False: L.bone(f"Loja_Bone_{r}_{c}", col, lj, (x, RY0 + 0.16, z - 0.05), M[cp], M[ab], rot=(math.radians(20), 0, math.pi), r=0.13)
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
L.poligono("Loja_Neon_Coroa", col, lj, [(px * 0.8, pz * 0.8) for px, pz in coroa], 0.03, (15.0, RY0 + 0.02, 2.1), NEON, bevel=0.004).rotation_euler = (0, 0, math.pi)
# provador (fundo, lado direito de quem entra) com cortina turquesa em pregas
pass  # provador: o funcional do Unity (cortina que abre/fecha)
if False: lx("Provador_Lateral", 10.55, 10.6, RY0, 52.5, 0.0, 2.3, "Grafite")
if False: lx("Provador_Varao", RX0, 10.6, 52.47, 52.49, 2.2, 2.22, "MetalEsc")
for k in range(0):
    x = RX0 + 0.04 + k * 0.15
    lx(f"Provador_Cortina_{k}", x, x + 0.15, 52.42 + (0.04 if k % 2 else 0.0), 52.46 + (0.04 if k % 2 else 0.0), 0.12, 2.18, "Turquesa")
# caixa (fundo, lado esquerdo de quem entra)
lx("Caixa_Balcao", 16.75, 18.6, 51.45, 52.05, 0.0, 1.0, "Turquesa", 0.01)
lx("Caixa_Tampo", 16.7, 18.65, 51.42, 52.08, 1.0, 1.05, "Amarelo", 0.005)
lx("Caixa_Registradora", 17.5, 17.9, 51.6, 51.9, 1.05, 1.2, "Escuro", 0.01)
# mesas de dobradas dos dois lados do corredor da porta
for i, (a, b) in enumerate(((12.3, 13.8), (16.2, 17.7))):
    lx(f"Mesa_{i}", a, b, 52.8, 53.6, 0.0, 0.72, "Escuro", 0.01)
    lx(f"Mesa_{i}_Tampo", a - 0.03, b + 0.03, 52.77, 53.63, 0.72, 0.76, "Madeira", 0.005)
    for q in range(3):
        x = a + 0.28 + q * 0.47
        for h in range(4):
            lx(f"Mesa_{i}_Dobrada_{q}_{h}", x - 0.16, x + 0.16, 53.05, 53.35, 0.76 + h * 0.035, 0.79 + h * 0.035, ("Creme", "Turquesa", "AmareloEsc", "Escuro")[(q + h + i) % 4], 0.006)

for _o in bpy.data.objects:             # porta antiga só em arame no contexto (no Unity ela some atrás da vitrine)
    if _o.name.endswith(("_PortaAco", "G124_Porta", "_Viga", "_Sacada", "_PlacaAntiga_SAI", "_Vidro_Alto", "_Porta", "_Vidros", "_Marquise", "_PortaSacada", "G121_Parede", "G122_Parede")): _o.hide_set(True); _o.hide_render = True   # sai no Unity também


# ------------------------------------------------ vitrine na calçada: arara com camisetas e moletom + expositor de bonés
ar = grupo("Arara_Roupas")
X0, X1, Y = 17.2, 18.75, 56.25
for i, x in enumerate((X0, X1)):
    caixa(f"Arara_Poste_{i}", x - 0.025, x + 0.025, Y - 0.025, Y + 0.025, 0.0, 1.65, "MetalEsc", pai=ar)
    caixa(f"Arara_Pe_{i}", x - 0.03, x + 0.03, Y - 0.3, Y + 0.3, 0.0, 0.04, "MetalEsc", pai=ar)
L.cilindro("Arara_Barra", col, ar, 0.02, X1 - X0 + 0.06, ((X0 + X1) / 2, Y, 1.62), M["MetalEsc"], rot=(0, math.radians(90), 0), seg=10)
# roupas da arara com a frente para a rua (giradas 180°), levemente viradas para quem passa
L.moletom("Arara_Moletom", col, ar, (17.45, Y + 0.03, 1.56), M["Escuro"], M["MetalEsc"], M["Amarelo"], M["Amarelo"], coroa, esc=1.0, rot=(0, 0, math.radians(155)))
for i, (x, c, d) in enumerate(((17.82, "Creme", "Turquesa"), (18.14, "Turquesa", "TurquesaEsc"), (18.46, "AmareloEsc", "Laranja"))):
    L.camiseta(f"Arara_Camiseta_{i + 1}", col, ar, (x, Y + 0.03, 1.56), M[c], M[d], esc=1.0, rot=(0, 0, math.radians(155)))
for i, x in enumerate((17.45, 17.82, 18.14, 18.46)):
    L.curva_tubo(f"Arara_Cabide_{i}", col, ar, [Vector((x, Y, 1.62)), Vector((x, Y, 1.57))], 0.008, M["Madeira"])
bo = grupo("Expositor_Bones")
caixa("Bones_Poste", 9.05, 9.11, 55.55, 55.61, 0.0, 1.7, "MetalEsc", pai=bo)
caixa("Bones_Pe", 8.9, 9.26, 55.4, 55.76, 0.0, 0.04, "MetalEsc", pai=bo)
for i, (z, c1, c2) in enumerate(((1.6, "Escuro", "Turquesa"), (1.3, "Turquesa", "Amarelo"), (1.0, "Amarelo", "Escuro"))):
    import bmesh
    bm_ = bmesh.new(); bmesh.ops.create_uvsphere(bm_, u_segments=12, v_segments=6, radius=0.12)
    for v in bm_.verts: v.co.z = max(v.co.z, 0.0) * 0.8
    me = bpy.data.meshes.new(f"Bone_{i}"); bm_.to_mesh(me); bm_.free()
    ob = L.ligar(bpy.data.objects.new(f"Bone_{i}_Copa", me), col, bo, M[c1]); ob.location = (9.08, 55.7, z)
    L.cilindro(f"Bone_{i}_Aba", col, bo, 0.11, 0.012, (9.08, 55.82, z + 0.01), M[c2], rot=(math.radians(-12), 0, 0), seg=12)

# ------------------------------------------------ prefab da loja: placa + fachada, pivô no pé da fachada (x 14, z 55 do Unity)
pf = L.vazio("PF_Shop_ReeloWear", L.colecao("PF_Shop_ReeloWear"))
pf.location = (14.0, 55.0, 0.0)
bpy.context.view_layer.update()
for filho in (bpy.data.objects.get("SIGN_ReeloWear"), fa):
    if filho is None: continue
    filho.parent = pf; filho.matrix_parent_inverse = pf.matrix_world.inverted()
bpy.context.view_layer.update()
print("fachada pronta:", len(col.all_objects), "objetos, triângulos:", L.triangulos(col))
