# PF_Shop_ReeloSkate — loja de skate no estilo da Reelo Pipas aprovada (17/10/2026).
# Placa SIGN_ReeloSkate: moldura roxa com friso rosa e parafusos, painel amarelo com rampa (half-pipe), estrelas e
# linhas de movimento em relevo, "REELO" branco e "SKATE" roxo (maior massa) com contorno marinho, coroa da marca,
# plaquinha de madeira "Skate Shop · Manobras" (Permanent Marker), skate DE VERDADE (asset) saindo pela esquerda e roda
# grande à direita, suportes com recuo de 0,30 m.
# Fachada: parede roxa-clara, marquise roxa com faixa quadriculada, vitrine de vidro, cavalete de shapes e banco na calçada.
# Loja (lógica de skate shop): parede de shapes na esquerda (2 fileiras de 9, estampa para a loja); painel perfurado na
# direita com trucks, jogos de rodas, rolamentos e lixas; vitrine-balcão de vidro no fundo com rodas e rolamentos;
# caixa no canto do fundo à esquerda; TV de MANOBRAS; caixote (funbox) com 2 skates montados e banco para provar.
import bpy, math, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\lojas_rodas")
import rodas_lib as R; importlib.reload(R)
import casca as K; importlib.reload(K)
L = R.L
from mathutils import Vector

# variante por prédio (17/10/2026): SUFIXO "" = casas (aprovada); "_Centro" = térreo de 4,2 m (parede pintada até 4,35 m, placa de 2,75 a 5,25 m)
SUFIXO = globals().get("SUFIXO", ""); ALT_PAREDE = globals().get("ALT_PAREDE", 5.6); PLACA_Z = globals().get("PLACA_Z", 3.25)
NOME = "ReeloSkate" + SUFIXO; OX = 14.0 + (0.0 if not SUFIXO else 40.0)
M = {k: R.mat("MAT_ReeloSkate_" + k, v[0], *v[1:]) for k, v in {
    "Roxo": ("#7a4fd8", 0.7), "RoxoEsc": ("#4b2f96", 0.7), "Rosa": ("#ff5fa2", 0.7), "Amarelo": ("#ffc93c", 0.7),
    "Branco": ("#ffffff", 0.8), "Marinho": ("#1d2b57", 0.7), "Laranja": ("#ff8a1f", 0.7), "Preto": ("#1b1c22", 0.6),
    "Madeira": ("#c99a5b", 0.8, 0.0, "madeira"), "Compensado": ("#d8b27a", 0.8, 0.0, "madeira"), "Metal": ("#9aa3ad", 0.35, 0.8),
    "Corda": ("#c99a5b", 0.9), "ParedeRoxa": ("#a98be8", 0.9, 0.0, "reboco"), "ParedeInt": ("#f6efe2", 0.9, 0.0, "pintura"),
    "Lambri": ("#6a45c9", 0.85, 0.0, "pintura"), "Piso": ("#9d9a94", 0.6, 0.0, "concreto"), "Teto": ("#fbf8f2", 0.9, 0.0, "pintura"),
    "Aluminio": ("#c9ced3", 0.3, 0.9, "aluminio"), "Aco": ("#b9bfc6", 0.3, 0.95), "AcoEsc": ("#3d434b", 0.45, 0.8),
    "Lixa": ("#16171b", 0.95), "Tela": ("#0e1830", 0.25, 0.0, None)}.items()}
M["Vidro"] = L.mat_vidro("MAT_ReeloSkate_Vidro"); M["Vidro"]["tipo"] = ""
M["Luz"] = L.mat_luz("MAT_ReeloSkate_Luz"); M["Luz"]["tipo"] = ""
M["TelaLuz"] = L.mat_luz("MAT_ReeloSkate_TelaLuz", "#ffd54a", 4.0); M["TelaLuz"]["tipo"] = ""
M["TelaFundo"] = L.mat_luz("MAT_ReeloSkate_TelaFundo", "#3a1f7a", 1.2); M["TelaFundo"]["tipo"] = ""
M["Neon"] = L.mat_luz("MAT_ReeloSkate_Neon", "#ff5fa2", 10.0); M["Neon"]["tipo"] = ""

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
    L.caixa_bevel(n, cs, fr, tam, loc, M["Roxo"], bevel=0.025)
fi = 0.035
for n, tam, loc in (("Friso_Topo", (W - 2 * FR + 0.02, 0.05, fi), (0, -PP - 0.02, H - FR - fi / 2)), ("Friso_Base", (W - 2 * FR + 0.02, 0.05, fi), (0, -PP - 0.02, FR + fi / 2)),
                    ("Friso_Esq", (fi, 0.05, H - 2 * FR), (-W / 2 + FR + fi / 2, -PP - 0.02, H / 2)), ("Friso_Dir", (fi, 0.05, H - 2 * FR), (W / 2 - FR - fi / 2, -PP - 0.02, H / 2))):
    L.caixa_bevel(n, cs, fr, tam, loc, M["Rosa"], bevel=0.01, seg=1)
for i, (x, z) in enumerate(((-W / 2 + FR / 2, H - FR / 2), (W / 2 - FR / 2, H - FR / 2), (-W / 2 + FR / 2, FR / 2), (W / 2 - FR / 2, FR / 2))):
    L.parafuso(f"Parafuso_{i}", cs, fr, (x, -FP - 0.012, z), M["Aco"])
bp = L.vazio("BackPanel", cs, raiz)
L.caixa_bevel("Painel", cs, bp, (W - 2 * FR + 0.04, PP, H - 2 * FR + 0.04), (0, -PP / 2, H / 2), M["Amarelo"], bevel=0.01, seg=1)
f0 = -PP
de = L.vazio("Decorative_Elements", cs, raiz)
# rampa half-pipe laranja na base (perfil curvo com borda/coping de aço)
def quarter(cx, lado, larg=0.75, alt=0.55, n=14):
    pts = [(cx, 0.17)]
    for k in range(n + 1):
        a = math.pi / 2 * k / n
        pts.append((cx + lado * (larg - larg * math.sin(a)), 0.17 + alt - alt * math.cos(a)))
    pts.append((cx + lado * larg, 0.17))
    return pts if lado < 0 else list(reversed(pts))
curva = [(-1.1 - 0.9 * math.sin(math.pi / 2 * k / 14), 0.79 - 0.62 * math.cos(math.pi / 2 * k / 14)) for k in range(15)]
L.poligono("Rampa_Esq", cs, de, [(-2.14, 0.17)] + curva + [(-2.14, 0.79)], 0.016, (0, f0, 0), M["Laranja"], bevel=0.004)
L.poligono("Rampa_Dir", cs, de, [(2.14, 0.79)] + [(-x, z) for x, z in reversed(curva)] + [(2.14, 0.17)], 0.016, (0, f0, 0), M["Laranja"], bevel=0.004)
L.poligono("Rampa_Chao", cs, de, [(-2.14, 0.17), (2.14, 0.17), (2.14, 0.25), (-2.14, 0.25)], 0.018, (0, f0, 0), M["RoxoEsc"], bevel=0.004)
for i, x in enumerate((-2.0, 2.0)):
    L.cilindro(f"Rampa_Coping_{i}", cs, de, 0.022, 0.2, (x, f0 - 0.02, 0.8), M["Aco"], rot=(0, math.radians(90), 0), seg=12)
# estrelas e linhas de movimento
def estrela(cx, cz, r):
    return [(cx + (r if k % 2 == 0 else r * 0.45) * math.cos(math.pi / 2 + math.pi * k / 5), cz + (r if k % 2 == 0 else r * 0.45) * math.sin(math.pi / 2 + math.pi * k / 5)) for k in range(10)]
for i, (cx, cz, r, c) in enumerate(((-1.55, 2.0, 0.12, "Branco"), (1.62, 2.02, 0.1, "Rosa"), (1.35, 1.75, 0.06, "Branco"), (-1.25, 1.75, 0.06, "Rosa"))):
    L.poligono(f"Estrela_{i}", cs, de, estrela(cx, cz, r), 0.02, (0, f0, 0), M[c], bevel=0.005)
for i, (z, x0, x1) in enumerate(((1.06, 1.45, 2.0), (0.86, 1.55, 2.05))):
    L.curva_tubo(f"Movimento_{i}", cs, de, [Vector((x0, f0 - 0.012, z)), Vector(((x0 + x1) / 2, f0 - 0.012, z + 0.015)), Vector((x1, f0 - 0.012, z))], 0.017, M["Branco"])
tm = L.vazio("Text_Main", cs, raiz)
L.palavra("REELO", cs, tm, "REELO", "LilitaOne-Regular", 0.66, 0.10, (0.05, f0, 1.66), M["Branco"], M["Marinho"], contorno=0.045, inclina=[3, -2, 2, -3, 2], sobe=[0.0, 0.02, 0.0, 0.02, 0.0])
L.palavra("SKATE", cs, tm, "SKATE", "LilitaOne-Regular", 0.92, 0.13, (0.02, f0, 0.9), M["Roxo"], M["Marinho"], contorno=0.05, inclina=[-3, 2, -2, 3, -2], sobe=[0.0, 0.03, 0.0, 0.03, 0.0])
lg = L.vazio("Logo_Main", cs, raiz)
coroa = [(-0.2, 0.0), (0.2, 0.0), (0.22, 0.2), (0.11, 0.1), (0.0, 0.24), (-0.11, 0.1), (-0.22, 0.2)]
L.poligono("Coroa_Contorno", cs, lg, [(x * 1.18, z * 1.18 - 0.02) for x, z in coroa], 0.05, (0.17, f0, 2.04), M["Marinho"], bevel=0.006)
L.poligono("Coroa", cs, lg, coroa, 0.09, (0.17, f0, 2.04), M["Rosa"], bevel=0.01)
ts = L.vazio("Text_Secondary", cs, raiz)
pz = 0.2
L.caixa_bevel("Plaquinha_Madeira", cs, ts, (2.05, 0.05, 0.34), (0.12, f0 - 0.16, pz + 0.17), M["Madeira"], bevel=0.02)
L.texto("Skate_Shop", cs, ts, "Skate Shop · Manobras", "PermanentMarker-Regular", 0.17, 0.02, (0.12, f0 - 0.195, pz + 0.16), M["Marinho"], bevel=0.003, res=1)
for i, x in enumerate((-0.72, 0.96)):
    L.curva_tubo(f"Corda_{i}", cs, ts, [Vector((x, f0 - 0.16, pz + 0.34)), Vector((x + 0.02, f0 - 0.18, pz + 0.47)), Vector((x, f0 - 0.15, pz + 0.58))], 0.012, M["Corda"])
    L.cilindro(f"Argola_{i}", cs, ts, 0.025, 0.02, (x, f0 - 0.19, pz + 0.3), M["Aco"], rot=(math.radians(90), 0, 0), seg=10)
# Icon_Left: skate montado de verdade (asset) 1,6×, em pé e inclinado, saindo pela borda esquerda, lixa para a placa
il = L.vazio("Icon_Left", cs, raiz, (-2.0, f0 - 0.36, 1.25)); il.rotation_euler = (0, math.radians(-18), 0)
sk = R.skate("Skate_Placa", cs, il, (0, 0, 0), rot=(-90, 0, 0), estampa=5)
sk.scale = (1.6, 1.6, 1.6)
# Icon_Right: roda de skate gigante (asset 9×, Ø 0,40 m) com risquinhos de giro
ir = L.vazio("Icon_Right", cs, raiz, (1.95, f0 - 0.22, 0.6)); ir.rotation_euler = (0, math.radians(10), math.radians(22))
R.roda_skate("Roda_Placa", cs, ir, (0, 0, 0), rot=(0, 0, 90), estampa=1, esc=9.0)
for i, a in enumerate((40, 70, 100)):
    aa = math.radians(a); r = 0.26
    L.curva_tubo(f"Giro_{i}", cs, ir, [Vector((r * math.cos(aa - 0.25), -0.1, r * math.sin(aa - 0.25))), Vector((r * math.cos(aa), -0.1, r * math.sin(aa))), Vector((r * math.cos(aa + 0.25), -0.1, r * math.sin(aa + 0.25)))], 0.012, M["Marinho"])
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
pw, mq, lj = K.casca(NOME, cf, fa, M, M["ParedeRoxa"], M["Marinho"], M["Rosa"], M["Roxo"], M["Lambri"], M["Rosa"], M["ParedeInt"], M["Piso"], M["Teto"], alt=ALT_PAREDE)
# faixa quadriculada preta e branca na testeira da marquise (2 fileiras)
for k in range(76):
    for j in range(2):
        x = -3.98 + k * 0.105
        cx(f"Marquise_Xadrez_{k}_{j}", x, x + 0.105, 1.56, 1.575, 2.24 + j * 0.105, 2.345 + j * 0.105, "Preto" if (k + j) % 2 == 0 else "Branco", pai=mq)
# estrelas pintadas na parede alta (fora da placa)
for i, (x, z, r) in enumerate([] if SUFIXO else ((-4.0, 4.6, 0.22), (-3.2, 3.6, 0.14), (3.4, 4.8, 0.2), (4.2, 3.7, 0.13))):
    o = L.poligono(f"Estrela_Parede_{i}", cf, pw, estrela(0, 0, r), 0.02, (x, 0.045, z), M["Amarelo" if i % 2 == 0 else "Rosa"], bevel=0.005); o.rotation_euler = (0, 0, math.pi)

# ---------------------------------------------------------------- loja por dentro
RX0, RX1, RY0, RH = K.RX0, K.RX1, K.RY0, K.RH
# parede da ESQUERDA (+x): ripado de madeira com 2 fileiras de 9 shapes em pé, estampa virada para a loja
cx("Ripado_Fundo", RX1 - 0.03, RX1, -3.6, -0.75, 0.45, 2.55, "Compensado", 0.004, pai=lj)
for k in range(8):
    z = 0.55 + k * 0.27
    cx(f"Ripado_Ripa_{k}", RX1 - 0.055, RX1 - 0.03, -3.6, -0.75, z, z + 0.07, "Madeira", 0.004, pai=lj)
for r, zc in enumerate((1.03, 2.0)):
    for k in range(9):
        y = -3.42 + k * 0.31
        R.skate(f"Loja_Shape_{r}_{k}", cf, lj, (RX1 - 0.19, y, zc), rot=(90, 0, 90), estampa=(r * 9 + k) % 11, trucks=False, rodas=False)
        for s in (-1, 1):
            L.cilindro(f"Loja_Shape_{r}_{k}_Pino_{s}", cf, lj, 0.008, 0.08, (RX1 - 0.09, y + s * 0.05, zc - 0.43), M["Aco"], rot=(0, math.radians(90), 0), seg=8)
# parede da DIREITA (−x): painel perfurado com trucks, jogos de rodas, rolamentos e lixas
R.prop("Loja_Painel_Pecas", cf, lj, "Painel_perfurado_de_parede", (RX0 + 0.04, -2.15, 0.75), tam=3.3, eixo=1)
for i, y in enumerate((-3.25, -2.6, -1.95, -1.3)):           # trucks (par) pendurados de lado
    t = bpy.data.objects.new(f"Loja_Truck_{i}", bpy.data.objects["SK_Trucks"].data); cf.objects.link(t); t.parent = lj
    t.matrix_basis = R.M_alvo((RX0 + 0.08, y, 1.95), (0, -90, 0), 1.0, (0, 0.015, 0.064))   # base do truck parafusada no painel, eixo em pé
    t.material_slots[0].link = 'OBJECT'; t.material_slots[0].material = bpy.data.materials[f"MAT_Skate_Estampa_{(i * 2) % 11}"]
for i, y in enumerate((-3.4, -2.75, -2.1, -1.45, -0.85)):           # jogos de 4 rodas no pino
    R.gancho_parede(f"Loja_Gancho_Rodas_{i}", cf, lj, (RX0 + 0.08, y, 1.42), (1, 0, 0), comp=0.16, m=M["AcoEsc"])
    for k in range(4):
        R.roda_skate(f"Loja_Rodas_{i}_{k}", cf, lj, (RX0 + 0.1 + 0.025 + k * 0.026, y, 1.42 + 0.005), rot=(0, 0, 0), estampa=(i * 3 + 1) % 11, esc=1.0)
for i, y in enumerate((-3.45, -3.05, -2.65, -2.25)):                # caixinhas de rolamento (ABEC)
    R.gancho_parede(f"Loja_Gancho_Rolamento_{i}", cf, lj, (RX0 + 0.08, y, 1.08), (1, 0, 0), comp=0.08, m=M["AcoEsc"])
    cx(f"Rolamento_Caixa_{i}", RX0 + 0.09, RX0 + 0.13, y - 0.06, y + 0.06, 0.9, 1.06, ("Rosa", "Amarelo", "Roxo", "Laranja")[i], 0.006, pai=lj)
    L.texto(f"Rolamento_Txt_{i}", cf, lj, "ABEC 7", "LilitaOne-Regular", 0.03, 0.002, (RX0 + 0.131, y, 0.99), M["Marinho"], bevel=0.0, rot=(0, 0, math.radians(90)))
    for k in range(2):
        L.cilindro(f"Loja_Rolamento_{i}_{k}", cf, lj, 0.011, 0.007, (RX0 + 0.135, y - 0.02 + k * 0.04, 0.94), M["Aco"], rot=(0, math.radians(90), 0), seg=16)
for i, y in enumerate((-1.7, -1.3, -0.9)):                          # rolos de lixa
    L.cilindro(f"Loja_Lixa_{i}", cf, lj, 0.05, 0.23, (RX0 + 0.12, y, 0.98), M["Lixa"], seg=24, bevel=0.003)
    L.cilindro(f"Loja_Lixa_{i}_Miolo", cf, lj, 0.02, 0.232, (RX0 + 0.12, y, 0.98), M["Amarelo"], seg=16)
# plaquinhas de categoria em cima de cada fileira do painel
for k, (txt, z, c) in enumerate((("TRUCKS", 2.1, "Roxo"), ("RODAS", 1.6, "Rosa"), ("ROLAMENTOS · LIXAS", 1.17, "Amarelo"))):
    cx(f"Placa_Categoria_{k}", RX0 + 0.075, RX0 + 0.095, -2.75, -1.55, z - 0.06, z + 0.06, c, 0.008, pai=lj)
    L.texto(f"Placa_Categoria_{k}_Txt", cf, lj, txt, "LilitaOne-Regular", 0.075, 0.004, (RX0 + 0.097, -2.15, z), M["Marinho" if c == "Amarelo" else "Branco"], bevel=0.0, rot=(0, 0, math.radians(90)))
# prateleira baixa com caixas de tênis e capacetes
cx("Prateleira_Baixa", RX0, RX0 + 0.45, -3.6, -0.7, 0.42, 0.46, "Madeira", 0.006, pai=lj)
for k, y in enumerate((-3.6, -0.73)):
    cx(f"Prateleira_Baixa_Pe_{k}", RX0, RX0 + 0.45, y, y + 0.03, 0.0, 0.42, "AcoEsc", 0.004, pai=lj)
for k in range(8):
    y = -3.45 + k * 0.34
    cx(f"Caixa_Tenis_{k}", RX0 + 0.06, RX0 + 0.38, y - 0.15, y + 0.15, 0.46, 0.58, ("Preto", "Rosa", "Roxo", "Laranja")[k % 4], 0.008, pai=lj)
    cx(f"Caixa_Tenis_{k}_Tampa", RX0 + 0.055, RX0 + 0.385, y - 0.155, y + 0.155, 0.58, 0.6, "Branco", 0.006, pai=lj)
for k, y in enumerate((-3.2, -1.2)):                                # capacetes (meia esfera com aba)
    import bmesh
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=16, radius=0.14)
    for v in bm.verts: v.co.z = max(v.co.z, -0.01); v.co.y *= 1.15
    me = bpy.data.meshes.new(f"Loja_Capacete_{k}"); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.new(f"Loja_Capacete_{k}", me); L.ligar(o, cf, lj, M[("Rosa", "Amarelo")[k]]); o.location = (RX0 + 0.25, y, 0.6 + 0.12)
# fundo: vitrine-balcão de vidro com rodas e rolamentos dentro (perfis de alumínio)
bx0, bx1, by0, by1 = -1.3, 0.9, -3.55, -3.0
cx("Balcao_Vidro_Base", bx0, bx1, by0, by1, 0.0, 0.3, "Preto", 0.01, pai=lj)
cx("Balcao_Vidro_Prateleira", bx0 + 0.03, bx1 - 0.03, by0 + 0.03, by1 - 0.03, 0.6, 0.615, "Vidro", pai=lj)
cx("Balcao_Vidro_Tampo", bx0, bx1, by0, by1, 0.98, 1.0, "Vidro", pai=lj)
cx("Balcao_Vidro_Frente", bx0, bx1, by1 - 0.01, by1, 0.3, 0.98, "Vidro", pai=lj)
for n, a, b in (("E", bx0, bx0 + 0.01), ("D", bx1 - 0.01, bx1)):
    cx(f"Balcao_Vidro_Lado_{n}", a, b, by0, by1, 0.3, 0.98, "Vidro", pai=lj)
for n, a, b, c, d, e, f in (("Topo_F", bx0, bx1, by1 - 0.02, by1, 0.97, 1.0), ("Topo_T", bx0, bx1, by0, by0 + 0.02, 0.97, 1.0),
                             ("Col_0", bx0, bx0 + 0.02, by1 - 0.02, by1, 0.3, 1.0), ("Col_1", bx1 - 0.02, bx1, by1 - 0.02, by1, 0.3, 1.0),
                             ("Base_F", bx0, bx1, by1 - 0.02, by1, 0.3, 0.33)):
    cx(f"Balcao_Vidro_Perfil_{n}", a, b, c, d, e, f, "Aluminio", pai=lj)
for k in range(8):
    R.roda_skate(f"Loja_Balcao_Roda_{k}", cf, lj, (bx0 + 0.18 + k * 0.25, -3.27, 0.615 + 0.022), rot=(0, 0, 0), estampa=(k * 2 + 3) % 11)
    R.roda_skate(f"Loja_Balcao_Roda_B_{k}", cf, lj, (bx0 + 0.18 + k * 0.25, -3.27, 0.3 + 0.022), rot=(0, 0, 90), estampa=(k + 5) % 11)
# fundo, canto esquerdo (+x): caixa (balcão do asset, frente decorada para a porta, vendedor atrás) com a registradora, rádio e relógio
bc = R.prop("Loja_Balcao_Caixa", cf, lj, "balcao_da_caixa_registradora", (3.2, -2.75, 0.0), rot=(0, 0, 180), tam=1.9, eixo=0)
bpy.context.view_layer.update(); a, b = R.bounds([o for o in bc.children if o.type == 'MESH'])
R.prop("Loja_Registradora", cf, lj, "caixa_registradora", (2.8, (a.y + b.y) / 2, b.z), rot=(0, 0, 0), tam=0.42, eixo=0)
R.prop("Loja_Relogio", cf, lj, "relogio", (3.45, RY0 + 0.03, 2.35), rot=(-90, 0, 0), tam=0.36, eixo=0, base="centro")
R.skate("Loja_Skate_Caixa", cf, lj, (3.65, (a.y + b.y) / 2, b.z), rot=(0, 0, 250), estampa=7)
# fundo, meio-direita: TV de MANOBRAS + coroa em neon rosa
cx("TV_Moldura", -1.2, 0.8, RY0, RY0 + 0.07, 1.35, 2.5, "Marinho", 0.02, pai=lj)
cx("TV_Tela", -1.14, 0.74, RY0 + 0.07, RY0 + 0.075, 1.41, 2.44, "TelaFundo", pai=lj)
L.texto("TV_Titulo", cf, lj, "MANOBRAS", "LilitaOne-Regular", 0.24, 0.006, (-0.2, RY0 + 0.08, 2.2), M["TelaLuz"], bevel=0.0, rot=(0, 0, math.pi))
for k, s in enumerate(("Ollie · Shove-it · Kickflip", "Heelflip · 50-50 · Boardslide", "Varial · 360 Flip")):
    L.texto(f"TV_Linha_{k}", cf, lj, s, "LilitaOne-Regular", 0.085, 0.004, (-0.2, RY0 + 0.08, 1.92 - k * 0.15), M["Branco"], bevel=0.0, rot=(0, 0, math.pi))
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
L.poligono("Loja_Neon_Coroa", cf, lj, [(px * 0.55, pz * 0.55) for px, pz in coroa], 0.03, (-0.2, RY0 + 0.02, 2.58), M["Neon"], bevel=0.004).rotation_euler = (0, 0, math.pi)
# skate de destaque na parede do fundo, à direita, em diagonal
R.skate("Loja_Skate_Destaque", cf, lj, (-2.9, RY0 + 0.13, 1.9), rot=(90, 35, 0), estampa=5)
# meio: caixote (funbox) de compensado com cantoneira de aço e 2 skates montados; banco para provar perto da parede
fx, fy = -2.2, -1.7
cx("Funbox_Corpo", fx - 0.8, fx + 0.8, fy - 0.45, fy + 0.45, 0.0, 0.35, "Compensado", 0.01, pai=lj)
for s in (-1, 1):
    cx(f"Funbox_Cantoneira_{s}", fx - 0.8, fx + 0.8, fy + s * 0.45 - 0.02, fy + s * 0.45 + 0.02, 0.33, 0.37, "Aco", 0.006, pai=lj)
R.skate("Loja_Skate_Funbox_0", cf, lj, (fx - 0.35, fy, 0.35), rot=(0, 0, 80), estampa=3)
R.skate("Loja_Skate_Funbox_1", cf, lj, (fx + 0.38, fy + 0.05, 0.35), rot=(0, 0, 100), estampa=9)
cx("Banco_Assento", 1.5, 2.9, -1.55, -1.15, 0.42, 0.47, "Madeira", 0.01, pai=lj)
for k, x in enumerate((1.58, 2.82)):
    cx(f"Banco_Pe_{k}", x - 0.03, x + 0.03, -1.52, -1.18, 0.0, 0.42, "AcoEsc", 0.006, pai=lj)

# ---------------------------------------------------------------- calçada: cavalete de shapes e banco
ex = L.vazio("Calcada_Skate", cf, fa)
cx("Cavalete_Base", 3.0, 4.6, 1.3, 1.6, 0.0, 0.06, "Madeira", 0.008, pai=ex)
cx("Cavalete_Encosto", 3.0, 4.6, 1.38, 1.44, 0.06, 0.95, "Madeira", 0.008, pai=ex, rot=(math.radians(8), 0, 0))
for k in range(4):
    R.skate(f"Calcada_Shape_{k}", cf, ex, (3.25 + k * 0.38, 1.6, 0.48), rot=(98, 0, 0), estampa=(k * 3 + 2) % 11, trucks=k % 2 == 0, rodas=k % 2 == 0)
cx("Banco_Calcada", -4.6, -3.2, 0.7, 1.05, 0.42, 0.47, "Madeira", 0.01, pai=ex)
for k, x in enumerate((-4.5, -3.3)):
    cx(f"Banco_Calcada_Pe_{k}", x - 0.03, x + 0.03, 0.72, 1.03, 0.0, 0.42, "AcoEsc", 0.006, pai=ex)

# ---------------------------------------------------------------- acabamento PBR, contexto e posição da loja
cont = R.acabamento(pf)
if not SUFIXO: K.contexto(NOME, OX)
pf.location = (OX, 0, 0)
bpy.context.view_layer.update()
print("loja de skate pronta:", len(col.all_objects), "objetos; triângulos placa", L.triangulos(cs), "fachada+loja", L.triangulos(cf), "acabamento", cont)
bpy.ops.wm.save_mainfile()
