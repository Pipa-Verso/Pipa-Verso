# SIGN_ReeloWear — placa 3D da Reelo Wear (guia de fachadas, referência ref_1): moldura amarela com trechos turquesa e
# parafusos, painel amarelo/turquesa com respingos de tinta e a silhueta da quebrada embaixo, coroa grande estourando
# a borda de cima, "REELO" creme pesado com contorno escuro e turquesa, "WEAR" em grafite laranja com sublinhado,
# plaquinha creme "Loja de Roupas"; camiseta no cabide à esquerda; boné na prateleira e arara com moletom e camisetas
# à direita (todos objetos separados). Monta a frente da Casa_G122 como contexto de escala (_Contexto_G122).
import bpy, math, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)
from mathutils import Vector

W, H = 4.6, 2.5
FR, FP, PP = 0.16, 0.15, 0.08
NOME = "SIGN_ReeloWear"
C = {k: L.mat("MAT_ReeloWear_" + k, v, *a) for k, (v, *a) in {
    "Amarelo": ("#ffc12e", 0.75), "AmareloEsc": ("#f2a516", 0.75), "Turquesa": ("#1fa6a0", 0.75), "TurquesaEsc": ("#137a76", 0.75),
    "Creme": ("#f6e7c8", 0.8), "Laranja": ("#ff8c1a", 0.7), "Escuro": ("#1d1f2b", 0.7), "Marinho": ("#1d2b57", 0.7),
    "Madeira": ("#c88a4d", 0.85), "Metal": ("#9aa3ad", 0.35, 0.8), "MetalEsc": ("#3b3f46", 0.4, 0.8), "Branco": ("#fff8ec", 0.85)}.items()}

col = L.colecao(NOME); L.limpar_colecao(col)
raiz = L.vazio(NOME, col)

# ------------------------------------------------ Frame: amarelo com trechos turquesa e parafusos
fr = L.vazio("Frame", col, raiz)
def barra_h(n, z, segs):
    x0 = -W / 2
    for i, (fr_, c) in enumerate(segs):
        w = W * fr_; L.caixa_bevel(f"{n}_{i}", col, fr, (w + 0.002, FP, FR), (x0 + w / 2, -FP / 2, z), C[c], bevel=0.02, seg=1); x0 += w
def barra_v(n, x, segs):
    z0 = FR
    for i, (fr_, c) in enumerate(segs):
        h = (H - 2 * FR) * fr_; L.caixa_bevel(f"{n}_{i}", col, fr, (FR, FP, h + 0.002), (x, -FP / 2, z0 + h / 2), C[c], bevel=0.02, seg=1); z0 += h
barra_h("Frame_Topo", H - FR / 2, [(0.3, "Amarelo"), (0.12, "Turquesa"), (0.4, "Amarelo"), (0.18, "Turquesa")])
barra_h("Frame_Base", FR / 2, [(0.22, "Turquesa"), (0.5, "Amarelo"), (0.13, "Turquesa"), (0.15, "Amarelo")])
barra_v("Frame_Esq", -W / 2 + FR / 2, [(0.35, "Turquesa"), (0.65, "Amarelo")])
barra_v("Frame_Dir", W / 2 - FR / 2, [(0.6, "Amarelo"), (0.4, "Turquesa")])
for i, (x, z) in enumerate(((-W / 2 + FR / 2, H - FR / 2), (W / 2 - FR / 2, H - FR / 2), (-W / 2 + FR / 2, FR / 2), (W / 2 - FR / 2, FR / 2), (0, FR / 2), (0, H - FR / 2))):
    L.parafuso(f"Parafuso_{i}", col, fr, (x, -FP - 0.012, z), C["Metal"])

# ------------------------------------------------ BackPanel: amarelo à esquerda, turquesa à direita, respingos e quebrada
bp = L.vazio("BackPanel", col, raiz)
L.caixa_bevel("Painel", col, bp, (W - 2 * FR + 0.04, PP, H - 2 * FR + 0.04), (0, -PP / 2, H / 2), C["Amarelo"], bevel=0.01, seg=1)
f0 = -PP
de = L.vazio("Decorative_Elements", col, raiz)
L.poligono("Painel_Turquesa", col, de, [(0.3, 0.17), (2.14, 0.17), (2.14, 2.33), (0.9, 2.33), (0.55, 1.9), (0.75, 1.4), (0.4, 0.9)], 0.008, (0, f0, 0), C["Turquesa"], bevel=0.0)
def mancha(cx, cz, r, n=9, s=0):
    import random; rnd = random.Random(s); return [(cx + r * (0.7 + 0.5 * rnd.random()) * math.cos(2 * math.pi * k / n), cz + r * (0.7 + 0.5 * rnd.random()) * math.sin(2 * math.pi * k / n)) for k in range(n)]
for i, (cx, cz, r, c) in enumerate(((-1.85, 2.0, 0.12, "Turquesa"), (-1.2, 2.15, 0.07, "Turquesa"), (1.9, 1.15, 0.1, "Amarelo"), (1.4, 2.1, 0.09, "Creme"), (-0.6, 0.35, 0.08, "Turquesa"), (0.85, 0.5, 0.09, "Creme"))):
    L.poligono(f"Respingo_{i}", col, de, mancha(cx, cz, r, s=i), 0.012, (0, f0, 0), C[c], bevel=0.003)
# quebrada em silhueta escura embaixo à esquerda: casinhas, poste e palmeira
for i, (x, w, h) in enumerate(((-2.0, 0.3, 0.42), (-1.68, 0.28, 0.3), (-1.42, 0.26, 0.5), (-1.14, 0.3, 0.34))):
    L.caixa_bevel(f"Quebrada_Casa_{i}", col, de, (w, 0.02, h), (x, f0 - 0.01, 0.17 + h / 2), C["Escuro"], bevel=0.004, seg=1)
    L.caixa_bevel(f"Quebrada_Janela_{i}", col, de, (w * 0.28, 0.012, h * 0.22), (x, f0 - 0.022, 0.17 + h * 0.62), C["Turquesa" if i % 2 else "AmareloEsc"], bevel=0.002, seg=1)
L.caixa_bevel("Quebrada_Poste", col, de, (0.03, 0.02, 0.75), (-0.92, f0 - 0.01, 0.55), C["Escuro"], bevel=0.003, seg=1)
L.curva_tubo("Quebrada_Fio", col, de, [Vector((-2.14, f0 - 0.012, 0.85)), Vector((-1.5, f0 - 0.012, 0.78)), Vector((-0.92, f0 - 0.012, 0.88))], 0.006, C["Escuro"])
L.caixa_bevel("Quebrada_Palmeira_Tronco", col, de, (0.035, 0.02, 0.6), (-1.95, f0 - 0.012, 0.75), C["Escuro"], bevel=0.003, seg=1, rot=(0, math.radians(-6), 0))
for k in range(5):
    L.caixa_bevel(f"Quebrada_Palmeira_Folha_{k}", col, de, (0.26, 0.015, 0.04), (-1.92 + 0.11 * math.cos(math.radians(30 + 30 * k)), f0 - 0.014, 1.06 + 0.05 * math.sin(math.radians(30 + 30 * k))), C["Escuro"], bevel=0.003, seg=1, rot=(0, math.radians(-150 + 50 * k), 0))

# ------------------------------------------------ Logo_Main: coroa grande estourando a borda de cima, com raios
lg = L.vazio("Logo_Main", col, raiz)
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
L.poligono("Coroa_Contorno", col, lg, [(x * 1.2, z * 1.2 - 0.04) for x, z in coroa], 0.06, (0.0, -FP - 0.02, 2.22), C["Escuro"], bevel=0.008)
L.poligono("Coroa", col, lg, coroa, 0.1, (0.0, -FP - 0.07, 2.22), C["Amarelo"], bevel=0.014)
L.poligono("Coroa_Base_Interna", col, lg, [(-0.24, 0.05), (0.24, 0.05), (0.24, 0.11), (-0.24, 0.11)], 0.02, (0.0, -FP - 0.17, 2.22), C["Escuro"], bevel=0.004)
for i, (x, z, a) in enumerate(((-0.62, 2.45, 35), (-0.72, 2.3, 65), (0.62, 2.45, -35), (0.72, 2.3, -65))):
    L.caixa_bevel(f"Raio_{i}", col, lg, (0.05, 0.04, 0.18), (x, -FP - 0.04, z), C["Turquesa"], bevel=0.012, seg=1, rot=(0, math.radians(a), 0))

# ------------------------------------------------ Text_Main: "REELO" creme pesado + "WEAR" grafite laranja com sublinhado
tm = L.vazio("Text_Main", col, raiz)
L.palavra("REELO", col, tm, "REELO", "LilitaOne-Regular", 0.74, 0.12, (0.0, f0, 1.62), C["Creme"], C["Escuro"],
          contorno=0.05, inclina=[4, -3, 2, -4, 3], sobe=[0.0, 0.03, -0.01, 0.02, 0.0], res=5)
L.palavra("WEAR", col, tm, "WEAR", "PermanentMarker-Regular", 0.72, 0.1, (0.05, f0, 0.98), C["Laranja"], C["Escuro"],
          contorno=0.045, inclina=[-5, 3, -2, 4], sobe=[0.0, 0.02, 0.0, 0.03], res=2)
# "WEAR" (fonte de grafite, contorno com centenas de pontos): malha reduzida pela metade; a borda áspera é do grafite
for o in bpy.data.objects:
    if o.name.startswith("WEAR_") and o.type == 'FONT' and not o.name.startswith("WEAR_Sub"):
        d = o.modifiers.new("Reduz", 'DECIMATE'); d.ratio = 0.45
L.curva_tubo("WEAR_Sublinhado", col, tm, [Vector((-0.7, f0 - 0.06, 0.62)), Vector((0.0, f0 - 0.07, 0.66)), Vector((0.75, f0 - 0.06, 0.6))], 0.028, C["Laranja"])

# ------------------------------------------------ Text_Secondary: plaquinha creme "Loja de Roupas" com parafusos
ts = L.vazio("Text_Secondary", col, raiz)
L.caixa_bevel("Plaquinha", col, ts, (1.75, 0.05, 0.32), (0.05, f0 - 0.05, 0.36), C["Creme"], bevel=0.03)
L.texto("Loja_de_Roupas", col, ts, "Loja de Roupas", "LilitaOne-Regular", 0.2, 0.02, (0.05, f0 - 0.085, 0.36), C["Escuro"], bevel=0.0, res=2)
for i, (x, a) in enumerate(((-0.8, 20), (-0.8, -20), (0.9, -20), (0.9, 20))):
    L.caixa_bevel(f"Traco_{i}", col, ts, (0.08, 0.012, 0.022), (x, f0 - 0.082, 0.36 + (0.04 if i % 2 == 0 else -0.04)), C["Laranja"], bevel=0.005, seg=1, rot=(0, math.radians(a), 0))
for i, (x, z) in enumerate(((-0.75, 0.47), (0.85, 0.47), (-0.75, 0.25), (0.85, 0.25))):
    L.parafuso(f"Plaquinha_Parafuso_{i}", col, ts, (x, f0 - 0.08, z), C["MetalEsc"], r=0.02)

# ------------------------------------------------ Icon_Left: camiseta creme no cabide (gola e mangas turquesa, coroa estampada)
il = L.vazio("Icon_Left", col, raiz, (-1.6, f0 - 0.12, 1.25)); il.rotation_euler = (0, math.radians(6), 0)
cam = [(-0.22, 0.42), (-0.1, 0.46), (0.1, 0.46), (0.22, 0.42), (0.5, 0.28), (0.42, 0.06), (0.3, 0.12), (0.3, -0.42), (-0.3, -0.42), (-0.3, 0.12), (-0.42, 0.06), (-0.5, 0.28)]
L.poligono("Camiseta", col, il, cam, 0.07, (0, 0, 0), C["Creme"], bevel=0.02)
L.poligono("Camiseta_Gola", col, il, [(-0.12, 0.46), (0.12, 0.46), (0.07, 0.38), (-0.07, 0.38)], 0.075, (0, -0.002, 0), C["Turquesa"], bevel=0.01)
for i, s in enumerate((-1, 1)):
    L.poligono(f"Camiseta_Barra_Manga_{i}", col, il, [(s * 0.42, 0.06), (s * 0.5, 0.28), (s * 0.45, 0.3), (s * 0.37, 0.09)], 0.075, (0, -0.002, 0), C["Turquesa"], bevel=0.008)
L.poligono("Camiseta_Coroa", col, il, [(x * 0.45, z * 0.45 - 0.02) for x, z in coroa], 0.075, (0, -0.002, -0.05), C["Turquesa"], bevel=0.006)
L.curva_tubo("Cabide_Gancho", col, il, [Vector((0, 0.03, 0.42)), Vector((0, 0.03, 0.62)), Vector((0.08, 0.03, 0.68)), Vector((0.06, 0.03, 0.58))], 0.012, C["MetalEsc"])
L.curva_tubo("Cabide_Ombros", col, il, [Vector((-0.4, 0.03, 0.3)), Vector((0, 0.03, 0.44)), Vector((0.4, 0.03, 0.3))], 0.018, C["Madeira"])

# ------------------------------------------------ Icon_Right: boné na prateleira + arara com moletom e camisetas
ir = L.vazio("Icon_Right", col, raiz, (1.5, f0, -0.55)); ir.scale = (1.35, 1.35, 1.35)
L.caixa_bevel("Prateleira", col, ir, (0.62, 0.22, 0.04), (0.1, -0.11, 1.62), C["Madeira"], bevel=0.008, seg=1)
for i, x in enumerate((-0.12, 0.32)):
    L.caixa_bevel(f"Prateleira_Mao_{i}", col, ir, (0.03, 0.18, 0.12), (x, -0.09, 1.55), C["MetalEsc"], bevel=0.005, seg=1)
bone = L.vazio("Bone", col, ir, (0.1, -0.16, 1.64))
bm_ = __import__("bmesh").new(); __import__("bmesh").ops.create_uvsphere(bm_, u_segments=16, v_segments=8, radius=0.17)
for v in bm_.verts: v.co.z = max(v.co.z, 0.0) * 0.8
me = bpy.data.meshes.new("Bone_Copa"); bm_.to_mesh(me); bm_.free()
L.ligar(bpy.data.objects.new("Bone_Copa", me), col, bone, C["Escuro"])
L.cilindro("Bone_Aba", col, bone, 0.15, 0.015, (0.0, -0.17, 0.01), C["Turquesa"], rot=(math.radians(12), 0, 0), seg=16).scale = (1.15, 1.0, 1.0)
L.poligono("Bone_Coroa", col, bone, [(x * 0.22, z * 0.22) for x, z in coroa], 0.02, (0.0, -0.15, 0.04), C["Amarelo"], bevel=0.003, rot=(math.radians(-20), 0, 0))
L.cilindro("Arara_Barra", col, ir, 0.022, 0.72, (0.12, -0.1, 1.28), C["MetalEsc"], rot=(0, math.radians(90), 0), seg=10)
for i, x in enumerate((-0.24, 0.48)):
    L.cilindro(f"Arara_Fixacao_{i}", col, ir, 0.03, 0.12, (x, -0.05, 1.28), C["MetalEsc"], rot=(math.radians(90), 0, 0), seg=10)
# roupas da arara: moletom preto (coroa amarela) e camisetas creme, turquesa e amarela, uma atrás da outra
L.moletom("Moletom", col, ir, (0.02, -0.12, 1.2), C["Escuro"], C["MetalEsc"], C["Amarelo"], C["Amarelo"], coroa, esc=0.82)
for i, (x, c, d) in enumerate(((0.19, "Creme", "Turquesa"), (0.32, "Turquesa", "TurquesaEsc"), (0.45, "AmareloEsc", "Laranja"))):
    L.camiseta(f"Camiseta_Arara_{i + 1}", col, ir, (x, -0.155 - 0.035 * i, 1.2), C[c], C[d], esc=0.8)
for i, (x, yc) in enumerate(((0.02, -0.095), (0.19, -0.13), (0.32, -0.165), (0.45, -0.2))):
    L.curva_tubo(f"Arara_Cabide_{i}", col, ir, [Vector((x - 0.1, yc, 1.22)), Vector((x, yc, 1.26)), Vector((x + 0.1, yc, 1.22))], 0.008, C["Madeira"])
    L.curva_tubo(f"Arara_Gancho_{i}", col, ir, [Vector((x, yc, 1.26)), Vector((x, -0.1, 1.31)), Vector((x + 0.03, -0.1, 1.29))], 0.006, C["MetalEsc"])

# ------------------------------------------------ Mounting_Brackets e Collider
mb = L.vazio("Mounting_Brackets", col, raiz)
for i, (x, z) in enumerate(((-1.6, 0.55), (1.6, 0.55), (-1.6, 1.95), (1.6, 1.95))):
    L.caixa_bevel(f"Suporte_{i}", col, mb, (0.08, 0.3, 0.08), (x, 0.15, z), C["MetalEsc"], bevel=0.01, seg=1)
    L.caixa_bevel(f"Suporte_{i}_chapa", col, mb, (0.18, 0.02, 0.18), (x, 0.3, z), C["MetalEsc"], bevel=0.005, seg=1)
cl = L.caixa_bevel("Collider", col, raiz, (W + 0.3, 0.6, H + 0.5), (0, -0.1, H / 2 + 0.2), None, bevel=0)
cl.display_type = 'WIRE'; cl.hide_render = True

# ------------------------------------------------ na Casa_G122: à esquerda da sacada (x 9,6..14,2), base a 3,25 m, 0,30 m da parede
raiz.location = (11.9, 55.3, 3.25); raiz.rotation_euler = (0, 0, math.radians(180))

# ------------------------------------------------ contexto Casa_G122 (medidas do Unity; não exporta)
cx = L.colecao("_Contexto_G122"); L.limpar_colecao(cx)
Mx = {k: L.mat("CTX_" + k, v) for k, v in {"Reboco2": "#f48989", "Laje": "#f3e9d6", "Vidro": "#2a3a4a", "Metal": "#3a3d40", "Marquise2": "#ffc6d9", "Viga": "#8a8f94", "Placa": "#bbbbbb", "Chao": "#b8b2a7", "Rua": "#3c3c3c", "Pessoa": "#e0a96d", "Sacada": "#2a2d31"}.items()}
def cbox(n, x0, x1, y0, y1, z0, z1, m):
    return L.caixa_bevel(n, cx, None, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), Mx[m], bevel=0)
cbox("G122_Parede", 9, 19, 48, 55, 0, 5.6, "Reboco2"); cbox("G122_Laje", 8.85, 19.15, 47.85, 55.15, 5.6, 6.38, "Laje")
cbox("G122_PortaAco", 11.2, 18.8, 55.0, 55.12, 0, 2.7, "Metal"); cbox("G122_Viga", 11.15, 18.85, 55.0, 55.45, 2.7, 3.2, "Viga")
cbox("G122_Marquise", 10, 18, 55.1, 56.5, 2.31, 2.39, "Marquise2"); cbox("G122_Vidro_Alto", 11.35, 18.65, 55.03, 55.04, 3.2, 4.9, "Vidro")
cbox("G122_Sacada", 14.72, 16.62, 55.0, 55.95, 2.8, 3.83, "Sacada"); cbox("G122_PortaSacada", 15.09, 16.25, 54.91, 55.08, 2.85, 4.89, "Vidro")
pa = cbox("G122_PlacaAntiga_SAI", 10, 18, 55.12, 55.2, 3.3, 4.2, "Placa"); pa.display_type = "WIRE"
cbox("G122_Porta", 9.5, 10.71, 54.94, 55.02, 0, 2.23, "Metal")
cbox("Calcada_G122", 7, 20, 55, 58, -0.1, 0.0, "Chao"); cbox("Rua_G122", 7, 20, 58, 66, -0.12, -0.02, "Rua")
L.cilindro("Pessoa_1_45m_G122", cx, None, 0.2, 1.45, (13.0, 57.2, 0.725), Mx["Pessoa"], seg=16)
bpy.context.view_layer.update()
print("placa pronta:", NOME, "objetos:", len(col.all_objects), "triângulos:", L.triangulos(col))
