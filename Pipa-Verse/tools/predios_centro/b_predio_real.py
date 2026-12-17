# [19/10/2026] Eduardo: "em vez de substituir os prédios antigos que faltaram, melhore eles, tá muito low poly, preciso de
# prédios realistas". Blender (fila_predios): refaz cada Predio_Q* que ficou (distribuicao2.json → lotes_antigos_que_ficam)
# no MESMO lote, altura e frente, com fachada de prédio brasileiro de verdade:
#  - parede com VÃOS reais (janela recuada 15 cm com requadro), peitoril de granito, esquadria de alumínio de correr
#    (2 folhas + trilho), vidro; grade nas janelas do 1º e 2º andar; ar-condicionado em parte das janelas;
#  - faixa de laje aparente em cada andar; sacadas com guarda-corpo de barras (prédios ≥4 andares, metade deles);
#  - térreo: lojas com porta de aço de enrolar (frisada) ou vitrine, placa, marquise; porta do prédio com grade;
#    revestimento de pedra até 1,1 m;
#  - cobertura: platibanda com rufo, caixa-d'água azul de fibra, casa de máquinas, antena.
# Local: frente = −Y do Blender (= +Z do Unity), pé-centro na origem. Exporta cenarios/Casas/Predios/reais/<lote>.glb e
# grava reais.json (lote → x, y, z, giro do Unity). Texturas: Assets/PipaVerse/Texturas (reboco_pintado, pedra, concreto,
# metal_pintado, laje), UV em metros.
import bpy, os, json, math, random
import numpy as np
D = r"D:\Pipa Verse\Pipa-Verse\tools\predios_centro"
OUTD = r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\Predios\reais"; os.makedirs(OUTD, exist_ok=True)
TEX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Texturas"
PROG = os.path.join(D, "progresso_reais.txt")
SO = globals().get("SO_LOTES")
dist = json.load(open(os.path.join(D, "distribuicao2.json"), encoding="utf8"))
Q = {x["nome"]: x for x in json.load(open(os.path.join(D, "predios_q.json"), encoding="utf8"))}
FR = json.load(open(os.path.join(D, "predios_q_frente.json"), encoding="utf8"))
CORES = [(0.86, 0.80, 0.68), (0.93, 0.92, 0.88), (0.95, 0.86, 0.60), (0.90, 0.72, 0.62), (0.74, 0.83, 0.74), (0.80, 0.80, 0.80),
         (0.70, 0.78, 0.86), (0.93, 0.78, 0.55), (0.82, 0.66, 0.58), (0.97, 0.95, 0.90)]
PLACAS = [(0.85, 0.12, 0.10), (0.10, 0.35, 0.75), (0.95, 0.75, 0.10), (0.10, 0.55, 0.30), (0.95, 0.45, 0.10), (0.55, 0.15, 0.55)]

# ------------------------------------------------------------------ materiais
def img(n, cor):
    for e in (".jpg", ".png"):
        p = os.path.join(TEX, n + e)
        if os.path.exists(p):
            im = bpy.data.images.load(p, check_existing=True)
            if not cor: im.colorspace_settings.name = "Non-Color"
            return im
def mat(nome, base=None, cor=(1, 1, 1), rough=0.8, metal=0.0, tile=3.0):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; bs = nt.nodes["Principled BSDF"]
    bs.inputs["Roughness"].default_value = rough; bs.inputs["Metallic"].default_value = metal
    m["tile"] = tile
    if base:
        c = img(base + "_cor", True)
        if c:
            tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = c
            mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1.0
            nt.links.new(tc.outputs[0], mix.inputs[6]); mix.inputs[7].default_value = (*cor, 1); nt.links.new(mix.outputs[2], bs.inputs["Base Color"])
        n = img(base + "_normal", False)
        if n:
            tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = n; nm = nt.nodes.new("ShaderNodeNormalMap")
            nt.links.new(tn.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], bs.inputs["Normal"])
        r = img(base + "_rugosidade", False)
        if r:
            tr = nt.nodes.new("ShaderNodeTexImage"); tr.image = r; nt.links.new(tr.outputs[0], bs.inputs["Roughness"])
    else:
        bs.inputs["Base Color"].default_value = (*cor, 1)
    return m

def mats_predio(k):
    cor = CORES[k % len(CORES)]
    return [mat(f"Reboco_{k % len(CORES)}", "reboco_pintado", cor, 0.9, 0, 2.5),      # 0 parede
            mat("Laje_aparente", "concreto", (0.88, 0.87, 0.84), 0.85, 0, 2.0),          # 1 faixas/laje/platibanda
            mat("Granito_peitoril", "pedra", (0.55, 0.53, 0.52), 0.35, 0, 1.0),          # 2 peitoril
            mat("Aluminio", "metal_pintado", (0.78, 0.79, 0.80), 0.45, 0.0, 1.0),        # 3 esquadria (t23 12/11: pintada, não metal)
            mat("Vidro_janela_real", None, (0.10, 0.13, 0.15), 0.05, 0.6),                # 4 vidro
            mat("Grade_ferro", "metal_pintado", (0.12, 0.12, 0.12), 0.6, 0.0, 1.0),       # 5 grade/guarda-corpo (t23: pintada)
            mat("Porta_aco", "metal_pintado", (0.55, 0.56, 0.57), 0.55, 0.0, 1.0),        # 6 porta de aço (t23: pintada)
            mat("Pedra_terreo", "pedra", (0.70, 0.66, 0.60), 0.6, 0, 1.2),                # 7 revestimento térreo
            mat(f"Placa_{k % len(PLACAS)}", None, PLACAS[k % len(PLACAS)], 0.4),         # 8 placa
            mat("Caixa_fibra_azul", None, (0.05, 0.25, 0.65), 0.35),                      # 9 caixa d'água
            mat("Ar_condicionado", None, (0.92, 0.92, 0.90), 0.5)]                        # 10 ar-condicionado

# ------------------------------------------------------------------ malha
class M:
    def __init__(s): s.v = []; s.f = []; s.mi = []
    def quad(s, a, b, c, d, mi):
        i = len(s.v); s.v += [a, b, c, d]; s.f.append((i, i + 1, i + 2, i + 3)); s.mi.append(mi)
    def box(s, x0, x1, y0, y1, z0, z1, mi, faces="xXyYzZ"):
        if x1 < x0: x0, x1 = x1, x0
        if y1 < y0: y0, y1 = y1, y0
        if z1 < z0: z0, z1 = z1, z0
        if "z" in faces: s.quad((x0, y0, z0), (x0, y1, z0), (x1, y1, z0), (x1, y0, z0), mi)
        if "Z" in faces: s.quad((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1), mi)
        if "y" in faces: s.quad((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), mi)
        if "Y" in faces: s.quad((x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1), mi)
        if "x" in faces: s.quad((x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1), mi)
        if "X" in faces: s.quad((x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1), mi)
    def cil(s, cx, cy, z0, z1, r0, r1, n, mi):
        for k in range(n):
            a, b = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
            s.quad((cx + r0 * math.cos(a), cy + r0 * math.sin(a), z0), (cx + r0 * math.cos(b), cy + r0 * math.sin(b), z0),
                   (cx + r1 * math.cos(b), cy + r1 * math.sin(b), z1), (cx + r1 * math.cos(a), cy + r1 * math.sin(a), z1), mi)
        # tampa
        i0 = len(s.v); s.v += [(cx + r1 * math.cos(2 * math.pi * k / n), cy + r1 * math.sin(2 * math.pi * k / n), z1) for k in range(n)]
        s.f.append(tuple(range(i0, i0 + n))); s.mi.append(mi)
    def objeto(s, nome, mats, colecao, pai):
        me = bpy.data.meshes.new(nome); me.from_pydata(s.v, [], s.f)
        for m in mats: me.materials.append(m)
        me.polygons.foreach_set("material_index", s.mi); me.update()
        o = bpy.data.objects.new(nome, me); colecao.objects.link(o); o.parent = pai
        uv_metros(o); return o

def uv_metros(o):
    me = o.data
    if not me.polygons: return
    tiles = np.array([(m.get("tile", 1.0) if m else 1.0) for m in me.materials], np.float32)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    n = len(me.polygons); nor = np.empty(n * 3, np.float32); me.polygons.foreach_get("normal", nor); nor = np.abs(nor.reshape(-1, 3))
    lt = np.empty(n, np.int32); me.polygons.foreach_get("loop_total", lt)
    mi = np.empty(n, np.int32); me.polygons.foreach_get("material_index", mi)
    lv = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", lv)
    pl = np.repeat(np.arange(n), lt); e = np.argmax(nor, 1)[pl]; p = co[lv]; t = tiles[np.clip(mi[pl], 0, len(tiles) - 1)]
    u = np.where(e == 0, p[:, 1], p[:, 0]); v = np.where(e == 2, p[:, 1], p[:, 2])
    lay = me.uv_layers.new(name="UVMap"); lay.data.foreach_set("uv", np.stack([u / t, v / t], 1).astype(np.float32).ravel())

# ------------------------------------------------------------------ fachada
def lado_xf(lado, W, Dp):
    """Sistema da face: (origem, eixo u ao longo da parede, normal para fora, comprimento)."""
    if lado == "F": return np.array([-W / 2, -Dp / 2, 0.0]), np.array([1.0, 0, 0]), np.array([0, -1.0, 0]), W
    if lado == "B": return np.array([W / 2, Dp / 2, 0.0]), np.array([-1.0, 0, 0]), np.array([0, 1.0, 0]), W
    if lado == "E": return np.array([-W / 2, Dp / 2, 0.0]), np.array([0, -1.0, 0]), np.array([-1.0, 0, 0]), Dp
    return np.array([W / 2, -Dp / 2, 0.0]), np.array([0, 1.0, 0]), np.array([1.0, 0, 0]), Dp

class Face:
    """Desenha na face: p(u, z, d) = origem + u*eu + z*Z + d*n (d>0 para fora)."""
    def __init__(s, m, lado, W, Dp): s.m = m; s.o, s.eu, s.n, s.L = lado_xf(lado, W, Dp)
    def P(s, u, z, d): q = s.o + s.eu * u + s.n * d; return (float(q[0]), float(q[1]), float(z))
    def ret(s, u0, u1, z0, z1, d, mi):        # retângulo virado para fora
        s.m.quad(s.P(u0, z0, d), s.P(u1, z0, d), s.P(u1, z1, d), s.P(u0, z1, d), mi)
    def caixa(s, u0, u1, z0, z1, d0, d1, mi):  # caixa alinhada à face
        a, b, c, d_ = s.P(u0, z0, d0), s.P(u1, z0, d0), s.P(u1, z0, d1), s.P(u0, z0, d1)
        A, B, C, D_ = [(x, y, z1) for x, y, _ in (a, b, c, d_)]
        m = s.m
        m.quad(d_, c, b, a, mi); m.quad(A, B, C, D_, mi)
        m.quad(a, b, B, A, mi); m.quad(b, c, C, B, mi); m.quad(c, d_, D_, C, mi); m.quad(d_, a, A, D_, mi)
    def vao(s, u0, u1, z0, z1, prof, mi_req):  # requadro do vão (4 faces internas)
        m = s.m; r = -prof
        m.quad(s.P(u0, z0, 0), s.P(u0, z0, r), s.P(u0, z1, r), s.P(u0, z1, 0), mi_req)
        m.quad(s.P(u1, z1, 0), s.P(u1, z1, r), s.P(u1, z0, r), s.P(u1, z0, 0), mi_req)
        m.quad(s.P(u1, z0, 0), s.P(u1, z0, r), s.P(u0, z0, r), s.P(u0, z0, 0), mi_req)
        m.quad(s.P(u0, z1, 0), s.P(u0, z1, r), s.P(u1, z1, r), s.P(u1, z1, 0), mi_req)

def parede_com_vaos(f, z0, z1, vaos, mi):
    """Parede da faixa [z0,z1] com vãos [(u0,u1,za,zb)] (ordenados): preenche pilaretes, peitoris e vergas."""
    u = 0.0
    for (a, b, za, zb) in vaos:
        if a > u: f.ret(u, a, z0, z1, 0, mi)
        if za > z0: f.ret(a, b, z0, za, 0, mi)
        if zb < z1: f.ret(a, b, zb, z1, 0, mi)
        u = b
    if u < f.L: f.ret(u, f.L, z0, z1, 0, mi)

def janela(f, a, b, za, zb, grade, ar, rng):
    R = 0.15
    f.vao(a, b, za, zb, R, 0)
    w = b - a; e = 0.05
    # caixilho (moldura) + trilho do meio + 2 folhas de vidro (folhas de correr, uma à frente da outra)
    f.caixa(a, b, za, za + e, -R, -R + 0.07, 3); f.caixa(a, b, zb - e, zb, -R, -R + 0.07, 3)
    f.caixa(a, a + e, za, zb, -R, -R + 0.07, 3); f.caixa(b - e, b, za, zb, -R, -R + 0.07, 3)
    m_ = (a + b) / 2
    f.caixa(m_ - 0.03, m_ + 0.03, za + e, zb - e, -R + 0.01, -R + 0.065, 3)
    f.ret(a + e, m_ + 0.03, za + e, zb - e, -R + 0.02, 4); f.ret(m_ - 0.03, b - e, za + e, zb - e, -R + 0.045, 4)
    # peitoril de granito (sai 4 cm, 3 cm de espessura, 5 cm a mais de cada lado)
    f.caixa(a - 0.05, b + 0.05, za - 0.03, za, -R, 0.04, 2)
    if grade:   # grade de ferro na frente da janela
        f.caixa(a, b, za + 0.02, za + 0.045, 0.02, 0.045, 5); f.caixa(a, b, zb - 0.045, zb - 0.02, 0.02, 0.045, 5)
        n = max(2, int(w / 0.12))
        for k in range(1, n):
            u = a + w * k / n; f.caixa(u - 0.008, u + 0.008, za + 0.02, zb - 0.02, 0.025, 0.041, 5)
    if ar:      # ar-condicionado de janela/split externo abaixo da janela
        u = a + w * rng.uniform(0.25, 0.75)
        f.caixa(u - 0.4, u + 0.4, za - 0.75, za - 0.2, 0.0, 0.33, 10)
        for k in range(6): f.caixa(u - 0.35, u + 0.35, za - 0.7 + k * 0.08, za - 0.68 + k * 0.08, 0.33, 0.345, 5)
        f.caixa(u - 0.42, u - 0.38, za - 0.8, za - 0.75, 0.0, 0.36, 5); f.caixa(u + 0.38, u + 0.42, za - 0.8, za - 0.75, 0.0, 0.36, 5)

def porta_aco(f, a, b, z0, z1, aberta):
    """Porta de aço de enrolar: frisos horizontais a cada 7 cm + caixa do rolo em cima; aberta = só a parte de cima."""
    zb = z1 - 0.35
    f.caixa(a - 0.05, b + 0.05, zb, z1, 0.0, 0.32, 6)                       # caixa do rolo
    f.caixa(a - 0.06, a, z0, zb, 0.0, 0.1, 6); f.caixa(b, b + 0.06, z0, zb, 0.0, 0.1, 6)   # guias
    zfim = zb - 0.9 if aberta else z0
    z = zb
    while z - 0.07 > zfim:
        f.caixa(a, b, z - 0.07, z - 0.035, 0.03, 0.06, 6); f.ret(a, b, z - 0.035, z, 0.03, 6); z -= 0.07
    f.caixa(a, b, zfim, zfim + 0.06, 0.03, 0.08, 6)                          # régua de baixo

def predio(nome, W, Dp, H, k, colecao, rng):
    mt = mats_predio(k)
    raiz = bpy.data.objects.new("PREDIO_REAL_" + nome, None); colecao.objects.link(raiz)
    HT = 4.2; HP = 3.0
    n_and = max(2, int(round((H - HT) / HP)) + 1)
    Hc = HT + HP * (n_and - 1)
    corpo, fach, terreo, topo, sac = M(), M(), M(), M(), M()
    sacadas = n_and >= 4 and rng.random() < 0.55
    for lado in "FBEX":
        f = Face(corpo, lado, W, Dp); fz = Face(fach, lado, W, Dp); ft = Face(terreo, lado, W, Dp); fs = Face(sac, lado, W, Dp)
        L = f.L; frente = lado == "F"; lateral = lado in "EX"
        # ---- térreo
        if frente:
            nl = max(1, int(L / 4.6)); pl = L / nl; vaos = []
            for i in range(nl):
                a, b = i * pl + 0.35, (i + 1) * pl - 0.35
                if i == nl // 2 and n_and >= 3:                                           # porta do prédio
                    pa, pb = (a + b) / 2 - 0.65, (a + b) / 2 + 0.65; vaos.append((pa, pb, 0.0, 2.5))
                    janela(ft, pa, pb, 0.02, 2.5, True, False, rng)
                    continue
                vaos.append((a, b, 0.0, 3.3))
                porta_aco(ft, a, b, 0.0, 3.3, rng.random() < 0.55)
                f.vao(a, b, 0.0, 3.3, 0.15, 7)
                ft.ret(a, b, 0.0, 3.3, -0.6, 4)                                          # vitrine/fundo da loja
                ft.caixa(a, b, 3.45, 4.05, 0.0, 0.12, 8)                                  # placa da loja
            parede_com_vaos(f, 0.0, HT, sorted(vaos), 0)
            ft.caixa(0, L, HT - 0.12, HT, 0.0, 1.0, 1)                                    # marquise
        else:
            vaos = []
            if not lateral:
                nj = max(1, int((L - 1.0) / 2.6))
                for i in range(nj):
                    c = (i + 0.5) * L / nj; vaos.append((c - 0.6, c + 0.6, 1.2, 2.5))
            parede_com_vaos(f, 0.0, HT, vaos, 0)
            for (a, b, za, zb) in vaos: janela(fz, a, b, za, zb, True, False, rng)
            ft.caixa(0, L, 0.0, 1.1, 0.0, 0.025, 7)                                       # rodapé de pedra
        # ---- andares
        nj = max(1, int((L - 0.8) / (2.4 if not lateral else 3.4)))
        for a_ in range(1, n_and):
            z0 = HT + HP * (a_ - 1); z1 = z0 + HP; vaos = []
            for i in range(nj):
                c = (i + 0.5) * L / nj
                if lateral and rng.random() < 0.35: continue                              # empena com menos janelas
                larg = 1.2 if not (frente and sacadas and i % 2 == 0) else 1.6
                alto = (z0 + 1.0, z0 + 2.2) if larg < 1.5 else (z0 + 0.02, z0 + 2.2)
                vaos.append((c - larg / 2, c + larg / 2, alto[0], alto[1]))
            parede_com_vaos(f, z0, z1, vaos, 0)
            for (a, b, za, zb) in vaos:
                janela(fz, a, b, za, zb, a_ <= 2 and za > z0 + 0.5, rng.random() < 0.18 and za > z0 + 0.5, rng)
                if za <= z0 + 0.05:                                                        # sacada
                    fs.caixa(a - 0.5, b + 0.5, z0 - 0.15, z0, 0.0, 1.1, 1)
                    fs.caixa(a - 0.5, b + 0.5, z0 + 1.05, z0 + 1.1, 1.05, 1.1, 5)
                    nb = int((b - a + 1.0) / 0.11)
                    for kk in range(nb + 1):
                        u = a - 0.5 + (b - a + 1.0) * kk / nb; fs.caixa(u - 0.01, u + 0.01, z0, z0 + 1.05, 1.06, 1.08, 5)
                    for u0 in (a - 0.5, b + 0.48):
                        fs.caixa(u0, u0 + 0.02, z0 + 1.05, z0 + 1.1, 0.0, 1.1, 5)
            fz.caixa(0, L, z0 - 0.1, z0 + 0.1, 0.0, 0.06, 1)                              # faixa de laje
        # ---- platibanda + rufo
        topo_f = Face(topo, lado, W, Dp)
        topo_f.caixa(0, L, Hc, Hc + 1.1, -0.15, 0.0, 0)                                  # platibanda maciça
        topo_f.caixa(-0.05, L + 0.05, Hc + 1.1, Hc + 1.16, -0.2, 0.05, 1)                 # rufo
    # laje de cobertura
    corpo.box(-W / 2 + 0.15, W / 2 - 0.15, -Dp / 2 + 0.15, Dp / 2 - 0.15, Hc, Hc + 0.02, 1, faces="Z")
    # casa de máquinas, caixa-d'água azul de fibra, antena
    if n_and >= 4:
        cx, cy = rng.uniform(-W / 4, W / 4), rng.uniform(0, Dp / 4)
        topo.box(cx - 1.6, cx + 1.6, cy - 1.4, cy + 1.4, Hc, Hc + 2.6, 0)
        topo.box(cx - 1.7, cx + 1.7, cy - 1.5, cy + 1.5, Hc + 2.6, Hc + 2.7, 1)
    for i in range(rng.randint(1, 2)):
        bx, by = rng.uniform(-W / 2 + 1.5, W / 2 - 1.5), rng.uniform(-Dp / 2 + 1.5, Dp / 2 - 1.5)
        topo.box(bx - 0.9, bx + 0.9, by - 0.9, by + 0.9, Hc, Hc + 0.5, 1)
        topo.cil(bx, by, Hc + 0.5, Hc + 1.6, 0.72, 0.85, 20, 9); topo.cil(bx, by, Hc + 1.6, Hc + 1.75, 0.85, 0.5, 20, 9)
    ax, ay = rng.uniform(-W / 3, W / 3), rng.uniform(-Dp / 3, Dp / 3)
    topo.box(ax - 0.02, ax + 0.02, ay - 0.02, ay + 0.02, Hc, Hc + 3.2, 5)
    for i in range(4): topo.box(ax - 0.5 + i * 0.05, ax + 0.5 - i * 0.05, ay - 0.01, ay + 0.01, Hc + 2.4 + i * 0.2, Hc + 2.42 + i * 0.2, 5)
    for nm, mm in (("Corpo", corpo), ("Fachada", fach), ("Terreo", terreo), ("Cobertura", topo), ("Sacadas", sac)):
        if mm.f: mm.objeto(nm, mt, colecao, raiz)
    return raiz, Hc

# ------------------------------------------------------------------ todos os lotes
open(PROG, "w", encoding="utf8").write("")
res = {}
lotes = SO or dist["lotes_antigos_que_ficam"]
for i, ln in enumerate(lotes):
    q = Q[ln]; f = FR.get(ln, [0, -1])
    dx, dz = q["max"][0] - q["min"][0], q["max"][2] - q["min"][2]
    W, Dp = (dx, dz) if f[1] != 0 else (dz, dx)
    H = q["max"][1] - q["min"][1]
    Hcorpo = H - 2.7 if H > 12 else H - 0.4
    giro = math.degrees(math.atan2(f[0], f[1]))
    bpy.data.batch_remove(list(bpy.data.objects)); bpy.ops.outliner.orphans_purge(do_recursive=True)
    rng = random.Random(hash(ln) & 0xffff)
    col = bpy.context.scene.collection
    raiz, Hc = predio(ln, W - 0.3, Dp - 0.3, Hcorpo, i, col, rng)
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUTD, ln + ".glb"), export_format="GLB", use_selection=False, export_image_format="JPEG")
    res[ln] = {"x": round((q["min"][0] + q["max"][0]) / 2, 2), "y": round(q["min"][1], 3), "z": round((q["min"][2] + q["max"][2]) / 2, 2),
               "giro": round(giro, 1), "larg": round(W, 2), "prof": round(Dp, 2), "alt": round(Hc + 1.16, 2)}
    open(PROG, "a", encoding="utf8").write(f"{i + 1}/{len(lotes)} {ln} {W:.1f}x{Dp:.1f} h{Hc:.1f}\n")
json.dump(res, open(os.path.join(D, "reais.json"), "w", encoding="utf8"), ensure_ascii=False, indent=1)
open(PROG, "a", encoding="utf8").write("FIM\n")
