# SIGN_BarbeariaDaQuebrada — placa 3D da Barbearia da Quebrada (guia de fachadas, referência ref_2): topo em arco,
# moldura vermelha com borda azul-marinho e cravos dourados, painel vermelho de tijolinho em cima e creme embaixo,
# barber poles cilíndricos reais nas laterais (listras em espiral, tampas pretas com aro dourado), medalhão no alto com
# rosto de barba, tesouras douradas e pentes em relevo, "BARBEARIA" creme com contorno marinho em leve arco, "DA" numa
# pílula marinho e "QUEBRADA" em grafite laranja com escorridos (legível). Contexto: frente da Casa_G124 (_Contexto_G124).
import bpy, bmesh, math, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)
from mathutils import Vector

NOME = "SIGN_BarbeariaDaQuebrada"
WP, HB, HA = 4.0, 2.25, 2.6          # painel: largura, altura nas laterais, altura no meio do arco
ARO = 0.14                           # largura da moldura
C = {k: L.mat("MAT_Barbearia_" + k, v, *a) for k, (v, *a) in {
    "Vermelho": ("#d7322b", 0.7), "VermelhoEsc": ("#a62222", 0.75), "Creme": ("#f6e6c6", 0.8), "Marinho": ("#1d2b57", 0.7),
    "Laranja": ("#ff9a1c", 0.7), "Dourado": ("#d9a43a", 0.35, 0.85), "Branco": ("#fbfaf6", 0.6), "Azul": ("#2459c9", 0.6),
    "Preto": ("#1b1b20", 0.45, 0.3), "Metal": ("#9aa3ad", 0.35, 0.8)}.items()}

col = L.colecao(NOME); L.limpar_colecao(col)
raiz = L.vazio(NOME, col)

def contorno_placa(inset=0.0, n=20):
    """Contorno da placa (base reta, laterais retas, topo em arco), recuado 'inset' para dentro."""
    x = WP / 2 - inset; zb = inset; zl = HB - inset; zt = HA - inset
    pts = [(-x, zb), (x, zb), (x, zl)]
    for k in range(1, n):
        t = k / n; px = x - 2 * x * t; pz = zl + (zt - zl) * math.sin(math.pi * t)
        pts.append((px, pz))
    pts.append((-x, zl))
    return pts

# ------------------------------------------------ BackPanel: base marinho (aparece como borda escura) + painéis
bp = L.vazio("BackPanel", col, raiz)
L.poligono("Base_Marinho", col, bp, contorno_placa(-0.05), 0.08, (0, 0, 0), C["Marinho"], bevel=0.01)
f0 = -0.08
# painel de baixo creme, painel de cima vermelho (tijolinho)
cre = [(x, z) for x, z in contorno_placa(ARO) if z <= 1.28] ; cre = [(-WP / 2 + ARO, ARO), (WP / 2 - ARO, ARO), (WP / 2 - ARO, 1.28), (-WP / 2 + ARO, 1.28)]
L.poligono("Painel_Creme", col, bp, cre, 0.02, (0, f0, 0), C["Creme"], bevel=0.0)
ver = [(-WP / 2 + ARO, 1.28), (WP / 2 - ARO, 1.28)] + [(x, z) for x, z in contorno_placa(ARO)[2:]]
L.poligono("Painel_Vermelho", col, bp, ver, 0.02, (0, f0, 0), C["Vermelho"], bevel=0.0)
de = L.vazio("Decorative_Elements", col, raiz)
for r, z in enumerate((1.5, 1.72, 1.94, 2.16)):
    L.caixa_bevel(f"Tijolo_Linha_{r}", col, de, (WP - 2 * ARO - 0.02, 0.008, 0.018), (0, f0 - 0.024, z), C["VermelhoEsc"], bevel=0.0)
    for k in range(9):
        x = -1.7 + k * 0.42 + (0.21 if r % 2 else 0)
        if abs(x) < 1.75: L.caixa_bevel(f"Tijolo_Junta_{r}_{k}", col, de, (0.016, 0.008, 0.2), (x, f0 - 0.024, z + 0.11), C["VermelhoEsc"], bevel=0.0)

# ------------------------------------------------ Frame: aro vermelho em relevo (segmentos ao longo do contorno) + cravos dourados
fr = L.vazio("Frame", col, raiz)
pts = contorno_placa(ARO / 2)
for i in range(len(pts)):
    a, b = Vector((pts[i][0], 0, pts[i][1])), Vector((pts[(i + 1) % len(pts)][0], 0, pts[(i + 1) % len(pts)][1]))
    d = b - a; L.caixa_bevel(f"Aro_{i}", col, fr, (d.length + 0.06, 0.08, ARO), ((a + b) * 0.5) + Vector((0, f0 - 0.04, 0)), C["Vermelho"], bevel=0.015, seg=1,
                           rot=(0, -math.atan2(d.z, d.x), 0))
L.caixa_bevel("Aro_Divisao", col, fr, (WP - 2 * ARO, 0.05, 0.06), (0, f0 - 0.025, 1.28), C["Marinho"], bevel=0.01, seg=1)
for i, (x, z) in enumerate(((-1.86, 0.07), (1.86, 0.07), (-1.86, 2.15), (1.86, 2.15), (-0.95, 0.07), (0.95, 0.07))):
    L.cilindro(f"Cravo_{i}", col, fr, 0.035, 0.03, (x, f0 - 0.095, z), C["Dourado"], rot=(math.radians(90), 0, 0), seg=12)

# ------------------------------------------------ Text_Main: "BARBEARIA" em leve arco, "DA" na pílula, "QUEBRADA" grafite
tm = L.vazio("Text_Main", col, raiz)
arco = [0.1 * (1 - ((i - 4) / 4) ** 2) for i in range(9)]
L.palavra("BARBEARIA", col, tm, "BARBEARIA", "LilitaOne-Regular", 0.5, 0.11, (0.0, f0 - 0.02, 1.62), C["Creme"], C["Marinho"],
          contorno=0.04, inclina=[3, -2, 2, -1, 0, 1, -2, 2, -3], sobe=arco, res=4)
for o in bpy.data.objects:
    if o.name.startswith("BARBEARIA_") and o.type == 'FONT':
        d = o.modifiers.new("Reduz", 'DECIMATE'); d.ratio = 0.6 if o.name.endswith("contorno") else 0.75
L.caixa_bevel("DA_Pilula", col, tm, (0.62, 0.05, 0.24), (0, f0 - 0.045, 1.13), C["Marinho"], bevel=0.08)
L.texto("DA", col, tm, "DA", "LilitaOne-Regular", 0.2, 0.03, (0, f0 - 0.08, 1.13), C["Creme"], bevel=0.004, res=4)
for i, s in enumerate((-1, 1)):
    for k, a in enumerate((25, -25)):
        L.caixa_bevel(f"DA_Traco_{i}_{k}", col, tm, (0.1, 0.012, 0.025), (s * 0.5, f0 - 0.04, 1.13 + (0.045 if k == 0 else -0.045)), C["Laranja"], bevel=0.006, seg=1, rot=(0, math.radians(a * s), 0))
L.palavra("QUEBRADA", col, tm, "QUEBRADA", "PermanentMarker-Regular", 0.66, 0.11, (0.0, f0 - 0.02, 0.66), C["Laranja"], C["Marinho"],
          contorno=0.04, inclina=[-3, 2, -2, 3, -2, 2, -3, 2], sobe=[0, 0.02, 0, 0.02, 0, 0.02, 0, 0.02], res=2)
for o in bpy.data.objects:
    if o.name.startswith("QUEBRADA_") and o.type == 'FONT':
        d = o.modifiers.new("Reduz", 'DECIMATE'); d.ratio = 0.35
for i, (x, h) in enumerate(((-1.18, 0.14), (-0.52, 0.2), (0.24, 0.12), (0.95, 0.17))):     # escorridos de tinta saindo da base das letras
    gota = [(-0.05, 0.08), (0.05, 0.08), (0.032, -h * 0.5), (0.03, -h)] + [(0.04 * math.cos(t), -h - 0.01 + 0.04 * math.sin(t)) for t in [math.radians(a) for a in range(0, -181, -30)]] + [(-0.03, -h), (-0.032, -h * 0.5)]
    L.poligono(f"Escorrido_{i}", col, tm, gota, 0.05, (x, f0 - 0.05, 0.47), C["Laranja"], bevel=0.012)
L.curva_tubo("QUEBRADA_Sublinhado", col, tm, [Vector((-1.05, f0 - 0.06, 0.22)), Vector((0.0, f0 - 0.07, 0.25)), Vector((1.05, f0 - 0.06, 0.2))], 0.022, C["Laranja"], res=4)

# ------------------------------------------------ Logo_Main: medalhão com rosto de barba (cabelo, barba e costeleta em relevo)
lg = L.vazio("Logo_Main", col, raiz, (0, f0 - 0.02, 2.42))
def circ(r, n=24, cz=0.0, cx=0.0): return [(cx + r * math.cos(2 * math.pi * k / n), cz + r * math.sin(2 * math.pi * k / n)) for k in range(n)]
L.poligono("Medalhao_Aro", col, lg, circ(0.36), 0.08, (0, 0, 0), C["Marinho"], bevel=0.015)
L.poligono("Medalhao_Fundo", col, lg, circ(0.29), 0.1, (0, 0, 0), C["Creme"], bevel=0.01)
L.poligono("Rosto_Cabelo", col, lg, [(-0.13, 0.06), (-0.15, 0.13), (-0.1, 0.2), (0.0, 0.22), (0.11, 0.19), (0.15, 0.12), (0.12, 0.06), (0.05, 0.1), (-0.06, 0.1)], 0.12, (0, 0, 0), C["Marinho"], bevel=0.006)
L.poligono("Rosto_Barba", col, lg, [(-0.12, 0.03), (-0.1, -0.08), (-0.04, -0.17), (0.04, -0.17), (0.1, -0.08), (0.12, 0.03), (0.08, -0.01), (0.04, -0.06), (-0.04, -0.06), (-0.08, -0.01)], 0.12, (0, 0, 0), C["Marinho"], bevel=0.006)
L.poligono("Rosto_Bigode", col, lg, [(-0.06, -0.01), (0.06, -0.01), (0.04, -0.035), (-0.04, -0.035)], 0.12, (0, 0, 0), C["Marinho"], bevel=0.004)

# ------------------------------------------------ tesouras douradas dos lados do medalhão e pentes nos cantos de baixo
def tesoura(nome, pai, loc, ang):
    g = L.vazio(nome, col, pai, loc); g.rotation_euler = (0, math.radians(ang), 0)
    for k, s in enumerate((1, -1)):
        L.poligono(f"{nome}_Lamina_{k}", col, g, [(-0.02, s * -0.035), (0.12, s * 0.055), (0.42, s * 0.03), (0.46, s * 0.0), (0.12, s * -0.01), (0.0, s * -0.04)], 0.03, (0, 0, 0), C["Dourado"], bevel=0.004).rotation_euler = (0, math.radians(s * 12), 0)
        aro = L.curva_tubo(f"{nome}_Argola_{k}", col, g, [Vector((-0.1 + 0.07 * math.cos(t), -0.012, s * 0.07 + 0.05 * math.sin(t))) for t in [2 * math.pi * j / 10 for j in range(11)]], 0.016, C["Dourado"], res=2)
    L.cilindro(f"{nome}_Pino", col, g, 0.02, 0.04, (0.0, -0.02, 0.0), C["Metal"], rot=(math.radians(90), 0, 0), seg=10)
    return g
de2 = L.vazio("Icons_Medalhao", col, raiz)
tesoura("Tesoura_Esq", de2, (-0.95, f0 - 0.06, 2.12), 160)
tesoura("Tesoura_Dir", de2, (0.95, f0 - 0.06, 2.12), 20)
def pente(nome, pai, loc, ang):
    g = L.vazio(nome, col, pai, loc); g.rotation_euler = (0, math.radians(ang), 0)
    L.caixa_bevel(f"{nome}_Lombo", col, g, (0.5, 0.03, 0.06), (0, 0, 0.05), C["Preto"], bevel=0.012, seg=1)
    for k in range(13):
        L.caixa_bevel(f"{nome}_Dente_{k}", col, g, (0.018, 0.026, 0.1), (-0.22 + k * 0.037, 0, -0.02), C["Preto"], bevel=0.0)
    return g
pente("Pente_Esq", de2, (-1.6, f0 - 0.05, 0.3), 28).scale = (0.7, 0.7, 0.7)
pente("Pente_Dir", de2, (1.6, f0 - 0.05, 0.3), -28).scale = (0.7, 0.7, 0.7)
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
L.poligono("Coroa_Dourada", col, de2, [(x * 0.28, z * 0.28) for x, z in coroa], 0.03, (0.62, f0 - 0.02, 1.95), C["Dourado"], bevel=0.004)

# ------------------------------------------------ Icon_Left / Icon_Right: barber poles reais (cilindro, listras em espiral, tampas)
def faixa_helice(nome, pai, r, z0, h, voltas, fase, larg, m, n=64):
    bm = bmesh.new(); vs = []
    for i in range(n + 1):
        t = i / n; a = fase + 2 * math.pi * voltas * t; z = z0 + (h - larg) * t
        vs.append((bm.verts.new((r * math.cos(a), r * math.sin(a), z)), bm.verts.new((r * math.cos(a), r * math.sin(a), z + larg))))
    for i in range(n): bm.faces.new((vs[i][0], vs[i + 1][0], vs[i + 1][1], vs[i][1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    for f in bm.faces:
        c = f.calc_center_median()
        if f.normal.dot(Vector((c.x, c.y, 0))) < 0: f.normal_flip()
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); return L.ligar(o, col, pai, m)
def poste(nome, x):
    g = L.vazio(nome, col, raiz, (x, -0.22, 0.0))
    R, Z0, Z1 = 0.15, 0.28, 2.05
    L.cilindro(f"{nome}_Vidro", col, g, R, Z1 - Z0, (0, 0, (Z0 + Z1) / 2), C["Branco"], seg=20)
    for k, (fase, m) in enumerate(((0.0, "Vermelho"), (math.pi * 2 / 3, "Azul"), (math.pi * 4 / 3, "Vermelho"))):
        faixa_helice(f"{nome}_Listra_{k}", g, R + 0.004, Z0, Z1 - Z0, 2.2, fase, 0.2, C[m], n=48)
    for k, (z, s) in enumerate(((Z1, 1), (Z0, -1))):
        L.cilindro(f"{nome}_Aro_{k}", col, g, R + 0.03, 0.06, (0, 0, z + s * 0.03), C["Dourado"], seg=22, bevel=0.01)
        L.cilindro(f"{nome}_Tampa_{k}", col, g, R + 0.01, 0.14, (0, 0, z + s * 0.13), C["Preto"], seg=22, bevel=0.03)
        bmq = bmesh.new(); bmesh.ops.create_uvsphere(bmq, u_segments=12, v_segments=6, radius=R * 0.85)
        for v in bmq.verts: v.co.z = abs(v.co.z) * 0.7 * s
        me = bpy.data.meshes.new(f"{nome}_Cupula_{k}"); bmq.to_mesh(me); bmq.free()
        cp = L.ligar(bpy.data.objects.new(f"{nome}_Cupula_{k}", me), col, g, C["Preto"]); cp.location = (0, 0, z + s * 0.2)
    L.caixa_bevel(f"{nome}_Braco", col, g, (0.22, 0.06, 0.06), (-math.copysign(0.13, x), 0.1, 1.17), C["Metal"], bevel=0.01, seg=1)
    return g
poste("Icon_Left", -2.2)
poste("Icon_Right", 2.2)

# ------------------------------------------------ Mounting_Brackets e Collider
mb = L.vazio("Mounting_Brackets", col, raiz)
for i, (x, z) in enumerate(((-1.4, 0.5), (1.4, 0.5), (-1.4, 1.9), (1.4, 1.9))):
    L.caixa_bevel(f"Suporte_{i}", col, mb, (0.08, 0.29, 0.08), (x, 0.145, z), C["Metal"], bevel=0.01, seg=1)
    L.caixa_bevel(f"Suporte_{i}_chapa", col, mb, (0.18, 0.02, 0.18), (x, 0.29, z), C["Metal"], bevel=0.005, seg=1)
cl = L.caixa_bevel("Collider", col, raiz, (4.8, 0.7, 2.75), (0, -0.15, 1.35), None, bevel=0)
cl.display_type = 'WIRE'; cl.hide_render = True

# ------------------------------------------------ na Casa_G124: em cima da porta (x 39,3..40,3), centro x 38,75, base 3,2 m, 0,29 m à frente da laje (z 55,11)
raiz.location = (38.75, 55.4, 3.2); raiz.rotation_euler = (0, 0, math.radians(180))

# ------------------------------------------------ contexto Casa_G124 (medidas do Unity; não exporta)
cx = L.colecao("_Contexto_G124"); L.limpar_colecao(cx)
Mx = {k: L.mat("CTX_" + k, v) for k, v in {"Reboco3": "#fada75", "Laje": "#f3e9d6", "Vidro": "#2a3a4a", "Tijolo": "#b5653f", "Lona": "#9a9a9a", "Chao": "#b8b2a7", "Rua": "#3c3c3c", "Pessoa": "#e0a96d", "Metal": "#3a3d40"}.items()}
def cbox(n, x0, x1, y0, y1, z0, z1, m): return L.caixa_bevel(n, cx, None, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), Mx[m], bevel=0)
cbox("G124_Parede_Baixa", 35.63, 41.69, 47.78, 54.61, 0, 2.8, "Reboco3"); cbox("G124_Laje", 35.48, 53.74, 47.63, 55.11, 2.8, 6.38, "Laje")
cbox("G124_Vidros", 36.88, 51.71, 54.64, 55.0, 1.3, 2.8, "Vidro"); cbox("G124_Tijolo", 41.71, 48.56, 48.06, 54.75, 0, 2.8, "Tijolo")
cbox("G124_Porta", 39.27, 40.28, 54.56, 54.63, 0, 2.14, "Metal")
tl = cbox("G124_Toldo_Cinza_SAI", 38.37, 41.17, 54.64, 56.34, 2.14, 2.97, "Lona"); tl.display_type = "WIRE"
cbox("Calcada_G124", 34, 45, 55, 58, -0.1, 0.0, "Chao"); cbox("Rua_G124", 34, 45, 58, 66, -0.12, -0.02, "Rua")
L.cilindro("Pessoa_1_45m_G124", cx, None, 0.2, 1.45, (37.0, 57.2, 0.725), Mx["Pessoa"], seg=16)
bpy.context.view_layer.update()
print("placa pronta:", NOME, "objetos:", len(col.all_objects), "triângulos:", L.triangulos(col))
