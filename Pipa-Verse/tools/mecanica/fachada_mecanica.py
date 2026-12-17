# [19/10/2026] Fachada da MECÂNICA na Casa_G129 (Vila; a "oficina" do Dono da oficina). Só fachada, sem parte interna.
# Coordenadas = Unity (Blender X = x, Y = z, Z = y): parede da frente em y 55,0, de x −13 a −1; laje 2,8..3,58 (beiral até 55,15).
# Peças da G129 hoje (para sair no Unity depois): Porta_01 (x −11,9), Metal_3a3d40 (porta de aço x −10,8..−1,2), Liso_0b0e12,
# Vidros, Metal_8a8f94 (viga), Placa/Placa.001, Toldo_*.
# Identidade: amarelo + preto (faixas de advertência), vermelho de detalhe, parede de reboco cinza claro com barrado chumbo,
# 2 portões de enrolar ondulados de verdade (perfil das lâminas em malha), porta de ferro com grade, placa 3D com chaves e
# engrenagem, guia rebaixada de concreto, pneus empilhados com banda de rodagem. Nada low poly.
import bpy, bmesh, math, os, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\fachadas")
import fachadas_lib as L
importlib.reload(L)
from mathutils import Vector, Matrix

TEX = r"D:\Pipa Verse\Pipa-Verse\tools\fachadas\texturas"
M = {k: L.mat("MAT_Mecanica_" + k, v, *a) for k, (v, *a) in {
    "Parede": ("#d6d1c6", 0.9), "Chumbo": ("#3b4047", 0.85), "Amarelo": ("#f2b705", 0.6), "Preto": ("#1c1d20", 0.6),
    "Vermelho": ("#d1302a", 0.6), "Branco": ("#f4f4f2", 0.7), "Portao": ("#9aa1a8", 0.55, 0.6), "Trilho": ("#6f767d", 0.5, 0.7),
    "Ferro": ("#2b2f33", 0.55, 0.5), "Concreto": ("#a9a69f", 0.95), "Borracha": ("#1a1a1b", 0.88), "Aro": ("#b8bdc2", 0.35, 0.9),
    "Oleo": ("#0c0b0a", 0.45), "Cinza": ("#8a8f95", 0.7), "Vidro": ("#3c4a52", 0.15, 0.2)}.items()}

# [20/10 T16] óleo realista (no jogo era um polígono quase preto opaco, "mancha chapada"): textura com miolo escuro, borda
# irregular esfumada e respingos (alfa), material transparente brilhante (igual ao MAT_Mecanica_Oleo do Unity, rugosidade 0,32)
OLEO_TEX = "D:/Pipa Verse/Pipa-Verse/tools/mecanica/texturas/T_Mecanica_Oleo.png"
def _oleo_transparente(m):
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF")
    img = nt.nodes.get("OleoTex") or nt.nodes.new("ShaderNodeTexImage"); img.name = "OleoTex"
    img.image = bpy.data.images.load(OLEO_TEX, check_existing=True); img.extension = 'CLIP'
    nt.links.new(img.outputs["Color"], b.inputs["Base Color"]); nt.links.new(img.outputs["Alpha"], b.inputs["Alpha"])
    b.inputs["Roughness"].default_value = 0.32; b.inputs["Metallic"].default_value = 0.0
    if hasattr(m, "surface_render_method"): m.surface_render_method = 'BLENDED'
    if hasattr(m, "blend_method"): m.blend_method = 'BLEND'
    if hasattr(m, "shadow_method"): m.shadow_method = 'NONE'
_oleo_transparente(M["Oleo"])

for c in ("FACADE_ReeloMecanica", "SIGN_ReeloMecanica", "PF_Shop_ReeloMecanica", "Contexto_G129"):
    cc = bpy.data.collections.get(c)
    if cc: L.limpar_colecao(cc)
for n in ("PF_Shop_ReeloMecanica",):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
col = L.colecao("FACADE_ReeloMecanica")
fa = L.vazio("FACADE_ReeloMecanica", col)

def caixa(n, x0, x1, y0, y1, z0, z1, m, bevel=0.0, pai=None, seg=1):
    return L.caixa_bevel(n, col, pai or fa, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), M[m], bevel=bevel, seg=seg)
def grupo(n, pai=None, loc=(0, 0, 0)):
    return L.vazio(n, col, pai or fa, loc)
def frente(n, loc, pai=None):
    """Grupo virado para a rua: dentro dele vale a convenção da lib (X = direita de quem olha, Z = cima, frente = −Y)."""
    g = L.vazio(n, col, pai or fa, loc); g.rotation_euler = (0, 0, math.pi); return g
def malha(nome, verts, faces, m, pai, suave=False, cc=None):
    me = bpy.data.meshes.new(nome); me.from_pydata(verts, [], faces); me.validate(); me.update()
    o = bpy.data.objects.new(nome, me); L.ligar(o, cc or col, pai, M[m] if isinstance(m, str) else m)
    if suave:
        for p in me.polygons: p.use_smooth = True
    return o

X0, X1, YP = -13.0, -1.0, 55.0           # parede da frente
PORTA = (-12.45, -11.35, 2.30)           # porta de pedestre (mesma posição da Casa_G129_Porta_01), do chão da calçada (0,16) a 2,30
CH = 0.16                                # calçada real em frente (raycast no Unity: Calcadas y 0,16 até z 58,4; asfalto 0,03)
VAOS = ((-10.8, -6.15), (-5.85, -1.25))  # portões de enrolar
HV, CX = 2.45, 2.8                       # topo do vão / fundo da laje

# ------------------------------------------------------------------ parede de reboco (pele de 2,5 cm sobre a parede da casa)
pw = grupo("Pintura_Parede")
cortes = [X0, PORTA[0], PORTA[1], VAOS[0][0], VAOS[0][1], VAOS[1][0], VAOS[1][1], X1]
caixa("Parede_Alta", X0, X1, YP, YP + 0.025, HV, CX, "Parede", pai=pw)
caixa("Parede_Porta_Topo", PORTA[0], PORTA[1], YP, YP + 0.025, PORTA[2], HV, "Parede", pai=pw)
for i, (a, b) in enumerate(((X0, PORTA[0]), (PORTA[1], VAOS[0][0]), (VAOS[0][1], VAOS[1][0]), (VAOS[1][1], X1))):
    caixa(f"Pilar_{i}", a, b, YP, YP + 0.025, 0.95, HV, "Parede", pai=pw)
    caixa(f"Rodape_{i}", a, b, YP, YP + 0.035, 0.1, 0.95, "Chumbo", pai=pw)          # barrado chumbo (sujeira de oficina)
    caixa(f"Faixa_Barrado_{i}", a - 0.002, b + 0.002, YP, YP + 0.04, 0.95, 0.99, "Preto", pai=pw)
# laje: frente pintada (2,8..3,58) com pingadeira
caixa("Laje_Frente", X0 - 0.15, X1 + 0.15, 55.15, 55.175, CX, 3.58, "Parede", pai=pw)
caixa("Laje_Pingadeira", X0 - 0.17, X1 + 0.17, 55.15, 55.2, CX - 0.03, CX + 0.02, "Chumbo", bevel=0.005, pai=pw)
caixa("Laje_Faixa_Topo", X0 - 0.15, X1 + 0.15, 55.15, 55.185, 3.5, 3.58, "Amarelo", pai=pw)

# faixas de advertência amarelo/preto nas quinas dos pilares que levam batida de carro (até 1,0 m), em relevo de tinta
def zebra(n, x0, x1, z0, z1, y):
    g = grupo(n, pai=pw)
    caixa(n + "_Fundo", x0, x1, y, y + 0.004, z0, z1, "Amarelo", pai=g)
    w = x1 - x0; H = z1 - z0; passo = 0.2; k = 0; t = -w
    def recorta(pol, dentro, corta):
        out = []
        for i in range(len(pol)):
            p, q = pol[i - 1], pol[i]
            if dentro(q):
                if not dentro(p): out.append(corta(p, q))
                out.append(q)
            elif dentro(p): out.append(corta(p, q))
        return out
    def corte_u(c):
        return lambda p, q: (c, p[1] + (q[1] - p[1]) * (c - p[0]) / (q[0] - p[0]))
    def corte_v(c):
        return lambda p, q: (p[0] + (q[0] - p[0]) * (c - p[1]) / (q[1] - p[1]), c)
    while t < H:
        h = passo * 0.5   # listra preta a 45°, mesma largura da amarela
        pol = [(0, t), (0, t + h), (w, t + h + w), (w, t + w)]
        for dentro, corta in ((lambda p: p[0] >= 0, corte_u(0)), (lambda p: p[0] <= w, corte_u(w)),
                              (lambda p: p[1] >= 0, corte_v(0)), (lambda p: p[1] <= H, corte_v(H))):
            if pol: pol = recorta(pol, dentro, corta)
        if len(pol) >= 3:
            area = 0.5 * abs(sum(pol[i][0] * pol[(i + 1) % len(pol)][1] - pol[(i + 1) % len(pol)][0] * pol[i][1] for i in range(len(pol))))
            if area > 1e-4:
                L.poligono(f"{n}_Preta_{k}", col, g, [(x0 + u, z0 + v) for u, v in pol], 0.003, (0, y + 0.007, 0), M["Preto"], bevel=0.0)
        t += passo; k += 1
    return g
for i, (a, b) in enumerate(((PORTA[1], VAOS[0][0]), (VAOS[0][1], VAOS[1][0]), (VAOS[1][1], X1))):
    zebra(f"Zebra_Pilar_{i}", a, b, CH, 0.94, YP + 0.035)

# ------------------------------------------------------------------ portões de enrolar (lâmina ondulada em malha de verdade)
def portao(n, x0, x1, z0, z1, y0):
    g = grupo(n)
    passo = 0.078; nl = int(round((z1 - z0) / passo)); passo = (z1 - z0) / nl; K = 12
    perfil = []
    for i in range(nl):
        for k in range(K):
            t = k / K
            d = 0.017 * math.sin(math.pi * t) ** 0.7 - (0.004 if k == 0 else 0.0)   # onda da lâmina + vinco na emenda
            perfil.append((z0 + (i + t) * passo, y0 + 0.006 + d))
    perfil.append((z1, y0 + 0.006))
    ncol = 9; xs = [x0 + (x1 - x0) * c / (ncol - 1) for c in range(ncol)]
    vs = []; fs = []
    for (z, y) in perfil:
        for x in xs: vs.append((x, y, z))
    nr = len(perfil)
    for r in range(nr - 1):
        for c in range(ncol - 1):
            a = r * ncol + c; fs.append((a, a + 1, a + ncol + 1, a + ncol))
    base = len(vs)                                  # costas planas + bordas fechadas
    for (z, y) in perfil: vs += [(x0, y0, z), (x1, y0, z)]
    for r in range(nr - 1):
        a = base + 2 * r; fs.append((a + 1, a, a + 2, a + 3))
        fs.append((r * ncol, a, a + 2, (r + 1) * ncol)[::-1]); fs.append(((r + 1) * ncol + ncol - 1, a + 3, a + 1, r * ncol + ncol - 1)[::-1])
    o = malha(n + "_Laminas", vs, fs, "Portao", g, suave=True)
    me = o.data
    for p in me.polygons: p.use_smooth = True
    # trilhos laterais (perfil U), soleira e régua de baixo com puxadores e orelhas de cadeado
    for i, x in enumerate((x0 - 0.05, x1)):
        caixa(f"{n}_Trilho_{i}", x, x + 0.05, y0 - 0.005, y0 + 0.07, z0, z1 + 0.02, "Trilho", bevel=0.006, pai=g)
        caixa(f"{n}_Trilho_{i}_Aba", x + (0.0 if i == 0 else 0.03), x + (0.02 if i == 0 else 0.05), y0 + 0.07, y0 + 0.075, z0, z1 + 0.02, "Trilho", pai=g)
    caixa(f"{n}_Regua", x0, x1, y0, y0 + 0.045, z0 - 0.0, z0 + 0.07, "Trilho", bevel=0.008, pai=g)
    caixa(f"{n}_Borracha", x0, x1, y0 + 0.005, y0 + 0.035, z0 - 0.012, z0, "Borracha", pai=g)
    for j, x in enumerate((x0 + (x1 - x0) * 0.25, x0 + (x1 - x0) * 0.75)):
        L.curva_tubo(f"{n}_Puxador_{j}", col, g, [Vector((x - 0.09, y0 + 0.045, z0 + 0.035)), Vector((x - 0.07, y0 + 0.1, z0 + 0.035)),
                                               Vector((x + 0.07, y0 + 0.1, z0 + 0.035)), Vector((x + 0.09, y0 + 0.045, z0 + 0.035))], 0.011, M["Ferro"])
    for j, x in enumerate((x0 + 0.12, x1 - 0.12)):
        caixa(f"{n}_Orelha_{j}", x - 0.02, x + 0.02, y0 + 0.045, y0 + 0.1, z0 + 0.0, z0 + 0.06, "Ferro", bevel=0.004, pai=g)
        caixa(f"{n}_Cadeado_{j}", x - 0.03, x + 0.03, y0 + 0.1, y0 + 0.125, z0 + 0.005, z0 + 0.07, "Amarelo", bevel=0.008, pai=g)
        L.curva_tubo(f"{n}_Cadeado_{j}_Arco", col, g, [Vector((x - 0.018, y0 + 0.112, z0 + 0.07)), Vector((x, y0 + 0.112, z0 + 0.115)), Vector((x + 0.018, y0 + 0.112, z0 + 0.07))], 0.005, M["Aro"])
    # bandô (caixa do rolo) em chapa dobrada, com parafusos
    caixa(f"{n}_Bando", x0 - 0.08, x1 + 0.08, y0, y0 + 0.34, z1, CX - 0.01, "Trilho", bevel=0.012, seg=2, pai=g)
    caixa(f"{n}_Bando_Dobra", x0 - 0.08, x1 + 0.08, y0 + 0.33, y0 + 0.35, z1 - 0.03, z1 + 0.02, "Trilho", bevel=0.004, pai=g)
    for j in range(7):
        x = x0 + (x1 - x0) * j / 6
        L.parafuso(f"{n}_Bando_Parafuso_{j}", col, g, (x, y0 + 0.352, (z1 + CX) / 2), M["Aro"], r=0.012)
    return g

for i, (a, b) in enumerate(VAOS):
    portao(f"Portao_{i}", a, b, CH, HV, YP + 0.035)
# placa de chapa parafusada no portão da direita: "NÃO ESTACIONE · ENTRADA E SAÍDA DE VEÍCULOS"
pl = frente("Placa_NaoEstacione", (-3.55, YP + 0.075, 1.55))
L.caixa_bevel("Placa_NaoEstacione_Chapa", col, pl, (0.8, 0.01, 0.42), (0, 0, 0), M["Branco"], bevel=0.012, seg=2)
L.caixa_bevel("Placa_NaoEstacione_Borda", col, pl, (0.76, 0.004, 0.38), (0, -0.006, 0), M["Vermelho"], bevel=0.01, seg=2)
L.caixa_bevel("Placa_NaoEstacione_Miolo", col, pl, (0.71, 0.004, 0.33), (0, -0.008, 0), M["Branco"], bevel=0.008, seg=2)
L.texto("Placa_NaoEstacione_T1", col, pl, "NÃO ESTACIONE", "LilitaOne-Regular", 0.11, 0.003, (0, -0.012, 0.06), M["Vermelho"], bevel=0.0)
L.texto("Placa_NaoEstacione_T2", col, pl, "ENTRADA E SAÍDA DE VEÍCULOS", "LilitaOne-Regular", 0.05, 0.003, (0, -0.012, -0.07), M["Preto"], bevel=0.0)
for j, (dx, dz) in enumerate(((-0.36, 0.17), (0.36, 0.17), (-0.36, -0.17), (0.36, -0.17))):
    L.parafuso(f"Placa_NaoEstacione_Parafuso_{j}", col, pl, (dx, -0.012, dz), M["Aro"], r=0.01)

# ------------------------------------------------------------------ porta de pedestre: ferro com vidro canelado e grade
pd = grupo("Porta_Pedestre")
pa, pb, ph = PORTA
caixa("Porta_Batente_Esq", pa - 0.05, pa, YP, YP + 0.09, CH, ph + 0.05, "Ferro", bevel=0.006, pai=pd)
caixa("Porta_Batente_Dir", pb, pb + 0.05, YP, YP + 0.09, CH, ph + 0.05, "Ferro", bevel=0.006, pai=pd)
caixa("Porta_Batente_Topo", pa - 0.05, pb + 0.05, YP, YP + 0.09, ph, ph + 0.05, "Ferro", bevel=0.006, pai=pd)
caixa("Porta_Folha", pa + 0.005, pb - 0.005, YP + 0.02, YP + 0.06, CH, ph - 0.005, "Ferro", bevel=0.008, pai=pd)
caixa("Porta_Almofada", pa + 0.1, pb - 0.1, YP + 0.06, YP + 0.075, CH + 0.12, 1.05, "Ferro", bevel=0.015, seg=2, pai=pd)
caixa("Porta_Vidro", pa + 0.1, pb - 0.1, YP + 0.055, YP + 0.062, 1.2, ph - 0.12, "Vidro", pai=pd)
for k in range(9):                                   # grade de barras redondas na frente do vidro
    x = pa + 0.12 + (pb - pa - 0.24) * k / 8
    L.cilindro(f"Porta_Grade_{k}", col, pd, 0.007, ph - 0.12 - 1.2 + 0.06, (x, YP + 0.085, (1.2 + ph - 0.12) / 2), M["Ferro"], seg=10)
for k, z in enumerate((1.18, ph - 0.1)):
    caixa(f"Porta_Grade_Travessa_{k}", pa + 0.1, pb - 0.1, YP + 0.075, YP + 0.095, z - 0.012, z + 0.012, "Ferro", bevel=0.004, pai=pd)
L.curva_tubo("Porta_Macaneta", col, pd, [Vector((pb - 0.12, YP + 0.062, 1.12)), Vector((pb - 0.12, YP + 0.11, 1.12)), Vector((pb - 0.26, YP + 0.11, 1.12))], 0.011, M["Aro"])
caixa("Porta_Espelho_Fechadura", pb - 0.15, pb - 0.09, YP + 0.06, YP + 0.07, 0.96, 1.18, "Aro", bevel=0.004, pai=pd)
caixa("Porta_Soleira", pa - 0.06, pb + 0.06, YP, YP + 0.12, CH - 0.02, CH + 0.015, "Concreto", bevel=0.006, pai=pd)
# número da casa + arandela + relógio de luz com eletroduto
nu = frente("Numero_129", (-11.07, YP + 0.03, 1.6))
L.caixa_bevel("Numero_Placa", col, nu, (0.26, 0.012, 0.14), (0, 0, 0), M["Preto"], bevel=0.01, seg=2)
L.texto("Numero_Texto", col, nu, "129", "LilitaOne-Regular", 0.1, 0.006, (0, -0.009, 0), M["Branco"], bevel=0.0)
ar = grupo("Arandela")
caixa("Arandela_Base", -11.98, -11.82, YP + 0.025, YP + 0.05, ph + 0.18, ph + 0.3, "Preto", bevel=0.01, pai=ar)
L.curva_tubo("Arandela_Braco", col, ar, [Vector((-11.9, YP + 0.05, ph + 0.24)), Vector((-11.9, YP + 0.22, ph + 0.27)), Vector((-11.9, YP + 0.3, ph + 0.22))], 0.012, M["Preto"])
L.cilindro("Arandela_Cupula", col, ar, 0.09, 0.07, (-11.9, YP + 0.3, ph + 0.18), M["Preto"], seg=24, bevel=0.01)
L.cilindro("Arandela_Lampada", col, ar, 0.055, 0.05, (-11.9, YP + 0.3, ph + 0.13), L.mat_luz("MAT_Mecanica_Luz", "#ffe7b8", 3.0), seg=20)
rl = grupo("Relogio_Luz")
caixa("Relogio_Caixa", -12.95, -12.6, YP + 0.025, YP + 0.2, 1.35, 1.85, "Cinza", bevel=0.012, seg=2, pai=rl)
caixa("Relogio_Visor", -12.88, -12.67, YP + 0.2, YP + 0.205, 1.6, 1.78, "Vidro", bevel=0.004, pai=rl)
L.cilindro("Relogio_Eletroduto", col, rl, 0.016, CX - 1.85, (-12.775, YP + 0.045, (1.85 + CX) / 2), M["Cinza"], seg=12)

# ------------------------------------------------------------------ guia rebaixada de concreto em frente aos portões (calçada real 0,16)
gr = grupo("Guia_Rebaixada")
YM0, YM1 = 58.24, 58.95                  # rampa na sarjeta: da face do meio-fio (ZC(x), y 0,16) até o asfalto (0,03); a guia de pedras (Objeto_4_Pedras, só no Unity) sai/chanfra em mecanica_integrar.cs
FS = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]   # T9 20/10: faces para FORA (antes estavam todas para dentro: rampa sumia no Unity)
LINHA_MF = [(-15.07, 58.298), (-13.09, 58.283), (-11.11, 58.268), (-9.12, 58.253), (-7.14, 58.238), (-5.16, 58.223), (-3.18, 58.208), (-1.19, 58.193), (0.79, 58.178), (2.77, 58.163)]
def ZC(x):   # T9 20/10: face real do meio-fio da MalhaViaria/Calcadas (inclinada); a borda de dentro da rampa encosta nela, sem fresta
    for (xa, za), (xb, zb) in zip(LINHA_MF, LINHA_MF[1:]):
        if x <= xb: return za + (zb - za) * max(0.0, (x - xa)) / (xb - xa)
    return LINHA_MF[-1][1]
HMID = 0.049   # fundo do rebaixo único do pilar: 4 mm acima da faixa branca (y 0,036 no meio da sarjeta, medido no Unity em 20/10)
def S(t):      # smoothstep: derivada zero nas duas pontas → encontro liso com a rampa e com o asfalto, sem vinco
    t = min(1.0, max(0.0, t)); return t * t * (3 - 2 * t)
def peca_lisa(n, xa, xb, hc):
    """T9 20/10 (igual ao Unity, t9_corrigir4.cs parte B): aba/rebaixo como superfície lisa. hc(x) = altura na face do meio-fio;
    em direção ao asfalto cai linear até 0,03 em YM1. Grade de 1,5 cm em X × 16 em Y; topo suave, laterais/fundo retos, sólido fechado."""
    def P(x, t):
        y0 = ZC(x); return (x, y0 + t * (YM1 - y0), 0.03 + (hc(x) - 0.03) * (1 - t))
    nx, nz = max(2, math.ceil((xb - xa) / 0.015)), 16
    xs = [xa + (xb - xa) * i / nx for i in range(nx + 1)]
    vs, fs, suaves = [], [], []
    def quad(a, b, c, d, fora, suave=False):
        pa, pb, pc = Vector(vs[a]), Vector(vs[b]), Vector(vs[c])
        if (pb - pa).cross(pc - pa).dot(Vector(fora)) < 0: a, b, c, d = d, c, b, a
        fs.append((a, b, c, d)); suaves.append(suave)
    idx = {}
    for i, x in enumerate(xs):
        for j in range(nz + 1):
            idx[i, j] = len(vs); vs.append(P(x, j / nz))
    for i in range(nx):
        for j in range(nz): quad(idx[i, j], idx[i + 1, j], idx[i + 1, j + 1], idx[i, j + 1], (0, 0, 1), True)
    def faixa(pts_top, fora):          # parede vertical do topo até -0,05 (vértices próprios: aresta viva com o topo)
        b0 = len(vs)
        for p in pts_top: vs.append(p); vs.append((p[0], p[1], -0.05))
        for k in range(len(pts_top) - 1): quad(b0 + 2 * k, b0 + 2 * k + 2, b0 + 2 * k + 3, b0 + 2 * k + 1, fora)
    faixa([P(x, 1.0) for x in xs], (0, 1, 0))                       # frente (asfalto)
    faixa([P(x, 0.0) for x in xs], (0, -1, 0))                      # costas (encostadas na face do meio-fio)
    faixa([P(xa, j / nz) for j in range(nz + 1)], (-1, 0, 0))       # pontas
    faixa([P(xb, j / nz) for j in range(nz + 1)], (1, 0, 0))
    b0 = len(vs)
    for x in xs: vs.append((x, ZC(x), -0.05)); vs.append((x, YM1, -0.05))
    for k in range(nx): quad(b0 + 2 * k, b0 + 2 * k + 2, b0 + 2 * k + 3, b0 + 2 * k + 1, (0, 0, -1))
    o = malha(n, vs, fs, "Concreto", gr)
    for pl, sv in zip(o.data.polygons, suaves): pl.use_smooth = sv
    return o
def rampa(n, x0, x1):
    vs = [(x0, ZC(x0), CH), (x1, ZC(x1), CH), (x1, YM1, 0.03), (x0, YM1, 0.03), (x0, ZC(x0), -0.05), (x1, ZC(x1), -0.05), (x1, YM1, -0.05), (x0, YM1, -0.05)]
    o = malha(n, vs, FS, "Concreto", gr)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > 0.3], offset=0.012, segments=2, affect='EDGES')
    bm.to_mesh(o.data); bm.free()
    return o
# abas lisas nas pontas de fora + rebaixo único entre os dois portões (as duas abas do pilar unidas), igual ao Unity
(R0a, R0b), (R1a, R1b) = (VAOS[0][0] + 0.35, VAOS[0][1] - 0.35), (VAOS[1][0] + 0.35, VAOS[1][1] - 0.35)   # -10,45..-6,50 e -5,50..-1,60
peca_lisa("Rampa_Aba_Esq", VAOS[0][0], R0a, lambda x: 0.03 + (CH - 0.03) * S((x - VAOS[0][0]) / (R0a - VAOS[0][0])))
peca_lisa("Rampa_Rebaixo_Pilar", R0b, R1a, lambda x: HMID + (CH - HMID) * S(abs(x - (R0b + R1a) / 2) / ((R1a - R0b) / 2)))
peca_lisa("Rampa_Aba_Dir", R1b, VAOS[1][1], lambda x: 0.03 + (CH - 0.03) * S((VAOS[1][1] - x) / (VAOS[1][1] - R1b)))
for i, (a, b) in enumerate(VAOS):
    rampa(f"Rampa_{i}", a + 0.35, b - 0.35)
    for j, (cx, cy, rx, ry) in enumerate(((a + 1.3, YP + 0.9, 0.36, 0.2), (b - 1.6, YP + 1.6, 0.24, 0.14))):   # manchas de óleo na calçada
        pts = [(cx + rx * (1 + 0.18 * math.sin(5 * t + j)) * math.cos(t), cy + ry * (1 + 0.15 * math.cos(3 * t)) * math.sin(t)) for t in [2 * math.pi * k / 20 for k in range(20)]]
        # [20/10 T16] 5 mm acima da calçada (2 mm piscava de longe) e UV planar por mancha: caixa da mancha -> círculo unitário,
        # girado (2·i+j)·1,7+0,4 rad para as 4 não ficarem iguais; a borda da textura some antes da borda do polígono
        vs = [(cx, cy, CH + 0.005)] + [(x, y, CH + 0.005) for x, y in pts]; fs2 = [(0, k + 1, (k + 1) % 20 + 1) for k in range(20)]
        o = malha(f"Mancha_Oleo_{i}_{j}", vs, fs2, "Oleo", gr)
        x0, x1 = min(v[0] for v in vs), max(v[0] for v in vs); y0, y1 = min(v[1] for v in vs), max(v[1] for v in vs)
        ga = (2 * i + j) * 1.7 + 0.4; cg, sg = math.cos(ga), math.sin(ga)
        uvl = o.data.uv_layers.new(name="UVMap")
        for lp in o.data.loops:
            vx, vy = vs[lp.vertex_index][0], vs[lp.vertex_index][1]
            ua, ub = (vx - x0) / (x1 - x0) * 2 - 1, (vy - y0) / (y1 - y0) * 2 - 1
            uvl.data[lp.index].uv = ((ua * cg - ub * sg) * 0.5 + 0.5, (ua * sg + ub * cg) * 0.5 + 0.5)

# ------------------------------------------------------------------ pneus empilhados na calçada (banda de rodagem em malha)
def pneu(n, pai, loc, R=0.315, W=0.205, ri=0.2, aro=False, cc=None):
    """Pneu deitado (eixo Z). Perfil fechado girado em 72 passos; a banda tem blocos (sulcos em ziguezague)."""
    perf = []
    for k in range(13):                                   # banda (topo→baixo da largura) por fora
        perf.append(("banda", R, W / 2 - W * k / 12))
    for k in range(1, 8):                                 # flanco de baixo: curva até o talão
        t = k / 8; perf.append(("flanco", R - (R - ri) * t, -W / 2 * (1 - 0.18 * math.sin(math.pi * t)) * (1 - 0.15 * t)))
    for k in range(0, 5):                                 # talão / furo
        t = k / 4; perf.append(("talao", ri, -W * 0.4 + W * 0.8 * t))
    for k in range(1, 8):                                 # flanco de cima
        t = 1 - k / 8; perf.append(("flanco", R - (R - ri) * t, W / 2 * (1 - 0.18 * math.sin(math.pi * t)) * (1 - 0.15 * t)))
    NA = 96; vs = []; fs = []
    for a in range(NA):
        ang = 2 * math.pi * a / NA
        for j, (tipo, r, z) in enumerate(perf):
            if tipo == "banda" and 1 <= j <= 11:
                lado = 0 if j < 6 else 1
                sulco = ((a + (2 if lado else 0)) % 4 < 2) or j in (3, 6, 9)
                r = r - (0.011 if sulco else 0.0)
            vs.append((loc[0] + r * math.cos(ang), loc[1] + r * math.sin(ang), loc[2] + z))
    P = len(perf)
    for a in range(NA):
        b = (a + 1) % NA
        for j in range(P):
            k = (j + 1) % P
            fs.append((a * P + j, a * P + k, b * P + k, b * P + j))   # [20/10 T10] ordem que dá normal p/ FORA (antes ficava p/ dentro: pneu 'quebrado' no Unity)
    o = malha(n, vs, fs, "Borracha", pai, suave=True, cc=cc)
    if aro:
        L.cilindro(n + "_Aro", cc or col, pai, ri + 0.005, W * 0.6, loc, M["Aro"], seg=48, bevel=0.01)
        L.cilindro(n + "_Cubo", cc or col, pai, 0.06, W * 0.62, loc, M["Ferro"], seg=24)
    return o
pn = grupo("Pneus")
for k in range(4):
    pneu(f"Pneu_Pilha_{k}", pn, (-11.08 + 0.012 * math.sin(k * 2.1), YP + 0.61 + 0.01 * math.cos(k), CH + 0.103 + k * 0.206))   # [20/10 T10] pilha toda sobre a calçada (borda real da Calcadas no Unity em z 55,275; antes metade do anel sobre o vão de 24 cm junto da parede)
pneu("Pneu_Encostado", pn, (0, 0, 0), aro=True)
mE = Matrix.Translation((-12.68, 0, 0)) @ Matrix.Rotation(math.radians(-66.4), 4, 'X')   # [20/10 T10] topo para a PAREDE, encostado a 23,6° (vão D·sen = 0,25 m): pé na calçada (z ≥ 55,285), topo no rodapé
for nm in ("Pneu_Encostado", "Pneu_Encostado_Aro", "Pneu_Encostado_Cubo"):
    o = bpy.data.objects[nm]; o.matrix_basis = mE @ o.matrix_basis
bpy.context.view_layer.update()
_vs = [o.matrix_world @ v.co for o in [bpy.data.objects['Pneu_Encostado']] for v in o.data.vertices]
_d = Vector((0, YP + 0.036 - min(v.y for v in _vs), CH - min(v.z for v in _vs)))   # 1 mm do rodapé (YP+0,035), banda no chão
for nm in ("Pneu_Encostado", "Pneu_Encostado_Aro", "Pneu_Encostado_Cubo"):
    o = bpy.data.objects[nm]; o.matrix_basis = Matrix.Translation(_d) @ o.matrix_basis
bpy.context.view_layer.update()
_vs = [bpy.data.objects['Pneu_Encostado'].matrix_world @ v.co for v in bpy.data.objects['Pneu_Encostado'].data.vertices]
print('pneu encostado: pé em y', round(min((v for v in _vs), key=lambda v: v.z).y, 3), 'topo y', round(min(v.y for v in _vs), 3))
caixa("Galao_Oleo", -10.62, -10.34, YP + 0.29, YP + 0.49, CH, CH + 0.4, "Vermelho", bevel=0.02, seg=2, pai=pn)   # [20/10 T10] sobre a calçada (antes YP+0,12..0,32, no vão)
L.cilindro("Galao_Oleo_Tampa", col, pn, 0.035, 0.04, (-10.48, YP + 0.39, CH + 0.42), M["Preto"], seg=16)

# ------------------------------------------------------------------ letreiro pintado na laje (serviços), dos dois lados da placa
lt = frente("Letreiro_Laje", (0, 55.178, 0))
for n, x, s in (("Esq", 11.4, "FREIOS · SUSPENSÃO"), ("Dir", 2.6, "INJEÇÃO · ELÉTRICA")):
    L.texto(f"Letreiro_{n}", col, lt, s, "LilitaOne-Regular", 0.24, 0.004, (x, -0.003, 3.17), M["Preto"], bevel=0.0)

# ------------------------------------------------------------------ PLACA 3D (guia: moldura, fundo, letras extrudadas, ícones)
SW, SH = 5.4, 1.7
sg = L.colecao("SIGN_ReeloMecanica")
raiz = L.vazio("SIGN_ReeloMecanica", sg); raiz.location = (-7.0, 55.42, 3.0 + SH / 2); raiz.rotation_euler = (0, 0, math.pi)
def sc(n, tam, loc, m, bevel=0.02, pai=None, seg=2):
    return L.caixa_bevel(n, sg, pai or raiz, tam, loc, M[m] if isinstance(m, str) else m, bevel=bevel, seg=seg)
fr = L.vazio("Frame", sg, raiz); bp = L.vazio("BackPanel", sg, raiz)
sc("Frame_Caixa", (SW, 0.16, SH), (0, 0.0, 0), "Preto", bevel=0.04, pai=fr, seg=3)
sc("BackPanel_Amarelo", (SW - 0.24, 0.02, SH - 0.24), (0, -0.085, 0), "Amarelo", bevel=0.02, pai=bp)
sc("BackPanel_Faixa_Vermelha", (SW - 0.24, 0.025, 0.5), (0, -0.09, -0.36), "Vermelho", bevel=0.01, pai=bp)
# xadrez de bandeira de corrida na base da moldura
dc = L.vazio("Decorative_Elements", sg, raiz)
nq = 40; lq = (SW - 0.24) / nq
for i in range(nq):
    for j in range(2):
        if (i + j) % 2 == 0: continue
        sc(f"Xadrez_{i}_{j}", (lq, 0.006, 0.07), (-(SW - 0.24) / 2 + lq * (i + 0.5), -0.1, -SH / 2 + 0.12 + 0.035 + j * 0.07), "Branco", bevel=0.0, pai=dc, seg=1)
sc("Xadrez_Fundo", (SW - 0.24, 0.004, 0.14), (0, -0.097, -SH / 2 + 0.19), "Preto", bevel=0.0, pai=dc, seg=1)
tm = L.vazio("Text_Main", sg, raiz); ts = L.vazio("Text_Secondary", sg, raiz)
L.palavra("Text_Main_REELO", sg, tm, "REELO", "LilitaOne-Regular", 0.62, 0.12, (0.35, -0.1, 0.22), M["Preto"], M["Branco"], contorno=0.035,
          inclina=[-3, 2, -2, 3, -2], sobe=[0.0, 0.02, -0.01, 0.02, 0.0])
L.palavra("Text_Secondary_AUTO", sg, ts, "AUTO MECÂNICA", "LilitaOne-Regular", 0.34, 0.08, (0.35, -0.11, -0.37), M["Branco"], M["Preto"], contorno=0.025)
# ícone da esquerda: duas chaves de boca cruzadas sobre engrenagem
ic = L.vazio("Icon_Left", sg, raiz); icx, icz = -1.95, 0.02
def engrenagem(n, pai, cx, cz, r, dentes, m, prof, y):
    pts = []
    for k in range(dentes * 4):
        t = 2 * math.pi * k / (dentes * 4); rr = r * (1.0 if (k % 4) in (1, 2) else 0.8)
        pts.append((cx + rr * math.cos(t), cz + rr * math.sin(t)))
    return L.poligono(n, sg, pai, pts, prof, (0, y, 0), M[m], bevel=0.008)
engrenagem("Icon_Engrenagem", ic, icx, icz, 0.5, 10, "Preto", 0.06, -0.095)
L.cilindro("Icon_Engrenagem_Miolo", sg, ic, 0.2, 0.03, (icx, -0.16, icz), M["Amarelo"], rot=(math.radians(90), 0, 0), seg=32)
def chave(n, pai, ang):
    g = L.vazio(n, sg, pai, (icx, -0.17, icz)); g.rotation_euler = (0, -ang, 0)
    L.caixa_bevel(n + "_Haste", sg, g, (0.13, 0.04, 0.95), (0, 0, 0), M["Aro"], bevel=0.02, seg=2)
    for s, sz in ((1, 1), (-1, -1)):
        pts = []
        for k in range(25):
            t = math.radians(-60 + 300 * k / 24) + (0 if s > 0 else math.pi)
            pts.append((0.15 * math.cos(t + math.pi / 2), 0.15 * math.sin(t + math.pi / 2)))
        for k in range(25):
            t = math.radians(240 - 300 * k / 24) + (0 if s > 0 else math.pi)
            pts.append((0.075 * math.cos(t + math.pi / 2), 0.075 * math.sin(t + math.pi / 2)))
        o = L.poligono(f"{n}_Boca_{'cima' if s > 0 else 'baixo'}", sg, g, pts, 0.04, (0, 0.02, sz * 0.52), M["Aro"], bevel=0.006)
    return g
chave("Icon_Chave_A", ic, math.radians(40)); chave("Icon_Chave_B", ic, math.radians(-40))
# ícone da direita: pneu de frente com aro
ir = L.vazio("Icon_Right", sg, raiz)
pneu("Icon_Pneu", ir, (0, 0, 0), R=0.4, W=0.16, ri=0.25, aro=True, cc=sg)
mI = Matrix.Translation((1.98, -0.14, 0.04)) @ Matrix.Rotation(math.radians(90), 4, 'X')
for nm in ("Icon_Pneu", "Icon_Pneu_Aro", "Icon_Pneu_Cubo"):
    o = bpy.data.objects[nm]; o.matrix_basis = mI @ o.matrix_basis
# suportes (mão-francesa) presos na laje, com recuo real
mb = L.vazio("Mounting_Brackets", sg, raiz)
for i, x in enumerate((-1.9, 1.9)):
    sc(f"Bracket_Placa_{i}", (0.08, 0.27, 0.08), (x, 0.2, -SH / 2 + 0.25), "Ferro", bevel=0.01, pai=mb)
    sc(f"Bracket_Placa_Alto_{i}", (0.08, 0.27, 0.08), (x, 0.2, SH / 2 - 0.3), "Ferro", bevel=0.01, pai=mb)
    sc(f"Bracket_Chapa_{i}", (0.18, 0.012, 0.95), (x, 0.335, 0.0), "Ferro", bevel=0.004, pai=mb)
L.vazio("Collider", sg, raiz)

# ------------------------------------------------------------------ contexto (só para ver no Blender; não vai para o Unity)
cx_ = L.colecao("Contexto_G129")
cm = L.mat("CTX_Cinza", "#8d8a85", 0.95)
def ctx(n, a, b, c, d, e, f):
    o = L.caixa_bevel(n, cx_, None, (b - a, d - c, f - e), ((a + b) / 2, (c + d) / 2, (e + f) / 2), cm, bevel=0.0); return o
ctx("CTX_Casa_G129", -13.0, -1.0, 47.0, 54.999, 0.0, 2.8)
ctx("CTX_Laje_G129", -13.15, -0.85, 46.85, 55.149, 2.8, 3.58)
ctx("CTX_Calcada", -16.0, 2.0, 55.0, 58.24, -0.05, 0.16)
ctx("CTX_Rua", -16.0, 2.0, 58.24, 64.0, -0.2, 0.03)
ctx("CTX_Vizinha_Esq", -19.0, -13.0, 47.0, 55.0, 0.0, 5.6)
ctx("CTX_Vizinha_Dir", -1.0, 4.0, 47.0, 55.0, 0.0, 3.0)
for o in cx_.objects: o.display_type = 'SOLID'

# ------------------------------------------------------------------ texturas (mesma regra das lojas: parede reboco; placa/letras ACM liso)
def imagem(nome, nc):
    im = bpy.data.images.get(nome) or bpy.data.images.load(os.path.join(TEX, nome), check_existing=True)
    im.colorspace_settings.name = "Non-Color" if nc else "sRGB"; return im
def variante(m, tipo, forca):
    nome = f"{m.name}_{tipo}"; v = bpy.data.materials.get(nome) or m.copy(); v.name = nome
    nt = v.node_tree; b = nt.nodes.get("Principled BSDF"); cor = tuple(m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value)
    for n in [n for n in nt.nodes if n.name.startswith("TX_")]: nt.nodes.remove(n)
    tc = nt.nodes.new("ShaderNodeTexCoord"); tc.name = "TX_coord"
    def img(n, arq, nc):
        t = nt.nodes.new("ShaderNodeTexImage"); t.name = "TX_" + n; t.image = imagem(arq, nc); nt.links.new(tc.outputs["UV"], t.inputs["Vector"]); return t
    mix = nt.nodes.new("ShaderNodeMix"); mix.name = "TX_mult"; mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs["Factor"].default_value = 1.0; mix.inputs[7].default_value = cor
    nt.links.new(img("cor", f"{tipo}_cor.png", False).outputs["Color"], mix.inputs[6]); nt.links.new(mix.outputs[2], b.inputs["Base Color"])
    nt.links.new(img("rug", f"{tipo}_rug.png", True).outputs["Color"], b.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nm.name = "TX_normalmap"; nm.inputs["Strength"].default_value = forca
    nt.links.new(img("normal", f"{tipo}_normal.png", True).outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    v["tipo_textura"] = tipo; v["material_base"] = m.name; return v
def acm(m):
    nome = f"{m.name}_acm"; v = bpy.data.materials.get(nome) or m.copy(); v.name = nome
    b = v.node_tree.nodes.get("Principled BSDF"); b.inputs["Roughness"].default_value = 0.16; b.inputs["Metallic"].default_value = 0.25
    try: b.inputs["Coat Weight"].default_value = 0.6; b.inputs["Coat Roughness"].default_value = 0.05
    except Exception: pass
    v["tipo_textura"] = "acm"; v["material_base"] = m.name; return v
def uv_caixa(o, esc):
    me = o.data; bm = bmesh.new(); bm.from_mesh(me); uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    mw = o.matrix_world; rot = mw.to_3x3()
    for f in bm.faces:
        n = rot @ f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            p = mw @ l.vert.co; u, v = ((p.y, p.z) if ax == 0 else (p.x, p.z) if ax == 1 else (p.x, p.y)); l[uv].uv = (u / esc, v / esc)
    bm.to_mesh(me); bm.free()
bpy.context.view_layer.update()
for c in (col, sg): L.para_malha(c)
bpy.context.view_layer.update()
TIPO = {"Parede": ("reboco", 1.5, 0.9), "Chumbo": ("reboco", 1.5, 0.9), "Portao": ("metal_pintado", 1.5, 0.6), "Trilho": ("metal_pintado", 1.5, 0.6),
        "Ferro": ("metal_pintado", 1.0, 0.5), "Concreto": ("concreto", 1.0, 0.7)}
cont = {}
for o in list(col.all_objects) + list(sg.all_objects):
    if o.type != 'MESH' or not o.material_slots or o.material_slots[0].material is None: continue
    base = bpy.data.materials.get(o.material_slots[0].material.get("material_base", o.material_slots[0].material.name))
    chave_m = base.name.replace("MAT_Mecanica_", "")
    em_placa = sg in o.users_collection
    if chave_m in TIPO and not em_placa:
        t, esc, forca = TIPO[chave_m]; o.material_slots[0].material = variante(base, t, forca); uv_caixa(o, esc); cont[t] = cont.get(t, 0) + 1
    elif chave_m in ("Amarelo", "Preto", "Vermelho", "Branco", "Aro") and (em_placa or o.name.startswith(("Placa_", "Numero_", "Galao_"))):
        o.material_slots[0].material = acm(base); cont["acm"] = cont.get("acm", 0) + 1

# ------------------------------------------------------------------ prefab: placa + fachada, pivô no pé da fachada (x −7, z 55 do Unity)
pf = L.vazio("PF_Shop_ReeloMecanica", L.colecao("PF_Shop_ReeloMecanica")); pf.location = (-7.0, 55.0, 0.0)
bpy.context.view_layer.update()
for filho in (raiz, fa):
    mw = filho.matrix_world.copy(); filho.parent = pf; filho.matrix_parent_inverse = pf.matrix_world.inverted()
bpy.context.view_layer.update()
print("fachada:", L.triangulos(col), "tri · placa:", L.triangulos(sg), "tri · texturas:", cont)
