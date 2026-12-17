# Laje Nova — gerador parte 3: vegetação, postes, lonas, vasos, praça, pátio, laje e texturas (05/10/2026).
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix
D = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
if D not in sys.path: sys.path.insert(0, D)
from ln_geo import *
from ln_planta import *
from ln_base import M, srgb, limpar, pm
from ln_predios import inst, dentro

TEX = r"D:\Pipa Verse\Pipa-Verse\Texturas Drive\convertidas"

def cota(p):
    """cota do chão no ponto (m), pela planta"""
    if dentro(p, pm(LAJE)): return Z_LAJE
    if dentro(p, pm(NIVEL_ALTO)): return Z_ALTO
    if dentro(p, pm(NIVEL_MEDIO)): return Z_MEDIO
    return Z_BAIXO

def chao_ray(x, y):
    dg = bpy.context.evaluated_depsgraph_get()
    ok, loc, *_ = bpy.context.scene.ray_cast(dg, Vector((x, y, 300)), Vector((0, 0, -1)))
    return loc.z if ok else 0.0

_AJ = None
def _chao(dg, x, y):
    """primeiro objeto de chão sob (x, y), atravessando árvores, prédios, postes, lonas e vasos"""
    o = Vector((x, y, 300))
    for _ in range(40):
        ok, loc, n, i, ob, mw = bpy.context.scene.ray_cast(dg, o, Vector((0, 0, -1)))
        if not ok: return None
        nm = ob.name
        if nm in ("Asfalto", "Sinalizacao", "Bueiros") or nm.startswith(("Escada", "Rampa_", "Ponte", "Passarela")): return "via"
        if nm.startswith(("Calcadas", "Patamar", "Chao_", "Praca_", "Patio_", "Laje_Principal", "Morro")): return "chao"
        o = loc - Vector((0, 0, 0.01))
    return None

def perto_escada(p, folga):
    """dentro do retângulo (com folga) de alguma escada da planta"""
    for nome, topo, dr, larg, zb, zt in ESCADAS:
        n = max(1, round((zt - zb) / 3.0)); comp = 1.5 + n * 16 * 0.27 + (n - 1) * 1.5
        T = Vector(P(*topo)); d = Vector((dr[0], -dr[1])).normalized(); q = Vector(p[:2]) - T
        s = q.dot(d); t = abs(q.dot(Vector((-d.y, d.x))))
        if -folga < s < comp + folga and t < larg / 2 + folga: return True
    return False

def sobre_via(x, y, folga=0.0):
    """True se o ponto (ou um círculo de raio 'folga' em volta) cai sobre asfalto, escada ou rampa"""
    dg = bpy.context.evaluated_depsgraph_get()
    for dx, dy in ((0, 0), (folga, 0), (-folga, 0), (0, folga), (0, -folga)) if folga else ((0, 0),):
        if _chao(dg, x + dx, y + dy) == "via": return True
    return False

def em_predio(p, folga=0.8):
    global _AJ
    if _AJ is None: _AJ = predios_ajustados()
    for n, X0, Y0, X1, Y1, *_ in _AJ:
        if X0 - folga < p[0] < X1 + folga and Y0 - folga < p[1] < Y1 + folga: return True
    return False

def lona(bm, cantos, flecha=0.25, m=0, n=6):
    """lona tensionada (sombreiro) com barriga: cantos = 3 ou 4 pontos 3D"""
    if len(cantos) == 3: cantos = [cantos[0], cantos[1], cantos[2], cantos[2]]
    A, B, C, Dd = [Vector(c) for c in cantos]
    g = []
    for i in range(n + 1):
        lin = []
        for j in range(n + 1):
            u, v = i / n, j / n
            p = A.lerp(B, u).lerp(Dd.lerp(C, u), v)
            p.z -= flecha * 4 * u * (1 - u) * 4 * v * (1 - v)
            lin.append(bm.verts.new(p))
        g.append(lin)
    for i in range(n):
        for j in range(n):
            try: bm.faces.new((g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1])).material_index = m
            except ValueError: pass

def mastro(bm, p, z0, h, m, r=0.05):
    cilindro(bm, p, r, z0, z0 + h, m, 8)

# ------------------------------------------------------------------ árvores e mata
def etapa_vegetacao():
    col = limpar("LN_Vegetacao"); rnd = random.Random(3)
    for i, (px, py) in enumerate(ARVORES):
        p = P(px, py); z = cota(p)
        if sobre_via(p[0], p[1], 1.2) or em_predio(p, 0.5) or perto_escada(p, 2.5): continue
        lib = "LIB_ArvoreGLB_4" if (px, py) == (755, 775) else rnd.choice(["LIB_ArvoreGLB_1", "LIB_ArvoreGLB_3", "LIB_ArvoreGLB_4", "LIB_ArvoreGLB_2"])
        h = 8.5 if (px, py) == (755, 775) else rnd.uniform(5.0, 7.0)
        zz = z + (2 * ESPELHO + 0.5 if (px, py) == (755, 775) else 0)
        _, _, dim = __import__("ln_predios").base_lib(lib)
        inst(f"Arvore_{i:02d}", lib, (p[0], p[1], zz), rnd.uniform(0, 6.28), col, None, (h / dim.z,) * 3)
    # mata no morro norte e na encosta direita
    k = 0
    for j in range(260):
        x = rnd.uniform(-122, 122); y = rnd.uniform(74, 128)
        z = chao_ray(x, y) - 0.3
        lib = rnd.choice(["LIB_ArvoreGLB_3", "LIB_ArvoreGLB_4", "LIB_ArvoreGLB_1"])
        _, _, dim = __import__("ln_predios").base_lib(lib)
        inst(f"Mata_{k:03d}", lib, (x, y, z), rnd.uniform(0, 6.28), col, None, (rnd.uniform(0.6, 1.0) * (1 if "Arbusto" in lib else 0.8),) * 3); k += 1
    # trepadeiras/arbustos no pé e no topo dos muros de contenção (como nas imagens)
    k = 0
    for poly, ids, zt, zp in ((NIVEL_ALTO, range(2, 13), Z_ALTO, Z_MEDIO), (NIVEL_MEDIO, [11, 12, 13, 14, 15, 17, 18, 19, 20], Z_MEDIO, Z_BAIXO)):
        m = pm(poly)
        for i in ids:
            a, b = Vector(m[i]), Vector(m[(i + 1) % len(m)]); L = (b - a).length; dd = (b - a).normalized(); nn = Vector((dd.y, -dd.x))
            if area(m) < 0: nn = -nn
            s = rnd.uniform(1, 4)
            while s < L:
                p = a + dd * s
                for off, z in ((1.4, zp), (-1.0, zt)):
                    q = p + nn * off
                    if not em_predio(q, 0.6) and abs(cota(q) - z) < 0.1 and not sobre_via(q.x, q.y, 1.0) and not perto_escada(q, 2.0) and rnd.random() < 0.7:   # 05/10: nunca na saída de escada
                        inst(f"Arbusto_muro_{k:03d}", "LIB_ArvoreGLB_3", (q.x, q.y, z), rnd.uniform(0, 6.28), col, None, (rnd.uniform(0.18, 0.28),) * 3); k += 1
                s += rnd.uniform(4, 8)
    print("vegetacao ok")

# ------------------------------------------------------------------ postes ornamentais (4 m) ao longo das ruas e da rampa
def poste_orn(bm, p, z):
    cilindro(bm, p, 0.16, z, z + 0.5, 0, 10)
    cilindro(bm, p, 0.07, z + 0.5, z + 3.6, 0, 8)
    cilindro(bm, p, 0.14, z + 3.6, z + 3.7, 0, 10)
    cilindro(bm, p, 0.2, z + 3.7, z + 4.15, 1, 10)
    cilindro(bm, p, 0.1, z + 4.15, z + 4.3, 0, 8)

def etapa_postes():
    col = limpar("LN_Postes"); bm = bmesh.new(); n = 0
    import ln_ruas
    for nome, (pts, larg, calc, pontas) in ln_ruas.todas_linhas().items():
        if calc <= 0: continue
        for lado in (-1, 1):
            for i, q in enumerate(reamostrar(pts, 16.0)[1:]):
                j = min(range(len(pts)), key=lambda k: (Vector(pts[k][:2]) - Vector(q[:2])).length)
                d = (Vector(pts[min(j + 1, len(pts) - 1)][:2]) - Vector(pts[max(j - 1, 0)][:2])).normalized()
                nn = Vector((-d.y, d.x)) * lado
                p = Vector(q[:2]) + nn * (larg / 2 + 0.45)          # 05/10: junto ao meio-fio (antes encostava nas fachadas/sacadas)
                if em_predio(p, 0.3) or abs(p.x) > 118 or p.y < -62 or sobre_via(p.x, p.y, 0.4): continue
                poste_orn(bm, p, q[2] + 0.15); n += 1
    ob = objeto("Postes_ornamentais", bm, [M("ferro"), mat("LN_Luminaria", srgb("fff1b8"), 0.3)], col)
    lm = bpy.data.materials["LN_Luminaria"]; b = lm.node_tree.nodes.get("Principled BSDF")
    b.inputs["Emission Color"].default_value = (1, 0.85, 0.55, 1); b.inputs["Emission Strength"].default_value = 1.5
    print("postes", n)

# ------------------------------------------------------------------ lonas, bandeirinhas, praça, pátio, laje
def etapa_lonas():
    col = limpar("LN_Lonas_e_mobiliario")
    cores = {"laranja": "f0a030", "azul": "2f55c8", "vermelha": "e04a3a", "verde": "4fa04a", "amarela": "f2c53d"}
    mats = [mat("LN_Lona_" + k, srgb(v), 0.7) for k, v in cores.items()] + [M("ferro"), mat("LN_Madeira", srgb("a0673a")), M("muro_claro"), mat("LN_Caixa_azul", srgb("1f4fb4"), 0.5)]
    mi = {k: i for i, k in enumerate(cores)}; FER, MAD, PED = 5, 6, 7
    SOMBREIROS = [  # (nome, cantos px, cota, cor, alturas dos cantos)
        ("Lona_Laje_Laranja", [(245, 135), (320, 140), (330, 175), (262, 160)], Z_LAJE, "laranja", (3.4, 2.6, 3.4, 2.6)),
        ("Lona_Laje_Azul", [(395, 32), (452, 35), (425, 52)], Z_LAJE, "azul", (3.2, 3.2, 2.5)),
        ("Lona_Patio_Laranja", [(930, 450), (985, 445), (990, 480), (935, 485)], Z_MEDIO, "laranja", (3.6, 2.8, 3.6, 2.8)),
        ("Lona_Patio_Vermelha", [(1080, 425), (1120, 418), (1105, 455)], Z_MEDIO, "vermelha", (3.6, 3.6, 2.6)),
        ("Lona_Patio_Azul", [(760, 475), (815, 470), (812, 512), (765, 515)], Z_MEDIO, "azul", (3.2, 2.6, 3.2, 2.6)),
        ("Lona_B7_Verde", [(1305, 85), (1350, 88), (1352, 130), (1308, 128)], Z_ALTO + 9, "verde", (2.8, 2.2, 2.8, 2.2)),
        ("Lona_L12_Laranja", [(990, 672), (1040, 672), (1040, 710), (990, 710)], 6.0, "laranja", (2.6, 2.0, 2.6, 2.0)),
        ("Lona_Quiosque", [(688, 652), (727, 652), (727, 702), (688, 702)], 3.0, "amarela", (0.8, 0.8, 0.4, 0.4)),
    ]
    for nome, cps, z, cor, hs in SOMBREIROS:
        bm = bmesh.new()
        cs = [(*P(*c), z + h) for c, h in zip(cps, hs)]
        lona(bm, cs, 0.2, mi[cor])
        for c in cs: mastro(bm, c[:2], z, c[2] - z + 0.15, FER)
        objeto(nome, bm, mats, col)
    # bandeirinhas de festa junina no pátio
    bm = bmesh.new(); rnd = random.Random(5)
    for a, b in [((900, 420), (1080, 430)), ((900, 500), (1080, 480)), ((950, 405), (1000, 510))]:
        A = Vector((*P(*a), Z_MEDIO + 4.2)); B = Vector((*P(*b), Z_MEDIO + 4.2)); L = (B - A).length; k = 0.0
        mastro(bm, A[:2], Z_MEDIO, 4.3, FER); mastro(bm, B[:2], Z_MEDIO, 4.3, FER)
        while k < L:
            p = A.lerp(B, k / L); p.z -= 0.8 * 4 * (k / L) * (1 - k / L); d = (B - A).normalized()
            v = [bm.verts.new(p - d * 0.13), bm.verts.new(p + d * 0.13), bm.verts.new(p + Vector((0, 0, -0.35)))]
            bm.faces.new(v).material_index = rnd.randint(0, 4); k += 0.45
    objeto("Bandeirinhas_Patio", bm, mats, col)
    # laje principal: caixa d'água azul sobre deck de madeira (fora do setor de lançamento), floreiras
    bm = bmesh.new(); c = Vector(P(155, 85))
    caixa(bm, c.x - 2.3, c.y - 2.3, Z_LAJE, c.x + 2.3, c.y + 2.3, Z_LAJE + 1.4, MAD)
    for sx in (-1, 1):
        for sy in (-1, 1):
            caixa(bm, c.x + sx * 2.3 - 0.08, c.y + sy * 2.3 - 0.08, Z_LAJE + 1.4, c.x + sx * 2.3 + 0.08, c.y + sy * 2.3 + 0.08, Z_LAJE + 2.4, MAD)
    for (a, b) in [((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))]:
        pa = c + Vector(a) * 2.3; pb = c + Vector(b) * 2.3
        caixa_rot(bm, (pa + pb) / 2, 4.6, 0.08, Z_LAJE + 2.25, Z_LAJE + 2.4, math.atan2(pb.y - pa.y, pb.x - pa.x), MAD)
    cilindro(bm, c, 1.5, Z_LAJE + 1.4, Z_LAJE + 3.5, 8, 24); cilindro(bm, c, 1.2, Z_LAJE + 3.5, Z_LAJE + 3.8, 8, 24)
    for p in [(300, 205), (440, 190), (135, 140), (480, 60)]:
        q = P(*p); caixa(bm, q[0] - 1.6, q[1] - 0.5, Z_LAJE, q[0] + 1.6, q[1] + 0.5, Z_LAJE + 0.6, PED)
    objeto("Laje_Caixa_e_Floreiras", bm, mats, col)
    # praça: bancos, pérgola vermelha, frades de ferro
    bm = bmesh.new(); zp = 2 * ESPELHO
    for (px, py, ang) in [(720, 780, 90), (790, 780, 90), (755, 745, 0), (755, 835, 0), (700, 820, 90), (810, 820, 90)]:
        q = P(px, py); a = math.radians(ang)
        caixa_rot(bm, q, 1.8, 0.45, zp + 0.42, zp + 0.48, a, MAD)
        for s in (-0.7, 0.7):
            caixa_rot(bm, (q[0] + math.cos(a) * s, q[1] + math.sin(a) * s), 0.12, 0.4, zp, zp + 0.42, a, FER)
    x0, y0 = P(822, 735); x1, y1 = P(860, 668)
    for x in (x0, x1):
        for y in (y0, y1): caixa(bm, x - 0.15, y - 0.15, zp, x + 0.15, y + 0.15, zp + 2.8, mi["vermelha"])
    for k in range(7):
        y = y0 + (y1 - y0) * k / 6; caixa(bm, x0, y - 0.06, zp + 2.8, x1, y + 0.06, zp + 3.0, mi["vermelha"])
    caixa(bm, x0 - 0.2, y0 - 0.1, zp + 2.6, x0 + 0.2, y1 + 0.1, zp + 2.8, mi["vermelha"]); caixa(bm, x1 - 0.2, y0 - 0.1, zp + 2.6, x1 + 0.2, y1 + 0.1, zp + 2.8, mi["vermelha"])
    for px in range(675, 880, 40):
        q = P(px, 872); cilindro(bm, (q[0], q[1] + 0.3), 0.12, 0, 0.9, FER, 8)
    objeto("Praca_Mobiliario", bm, mats, col)
    print("lonas ok")

# ------------------------------------------------------------------ vasos (só no chão: praça, pátio, laje, calçadas)
def etapa_vasos():
    col = limpar("LN_Vasos"); rnd = random.Random(9); n = 0
    pontos = [(700, 760, 0.375), (810, 760, 0.375), (700, 850, 0.375), (810, 850, 0.375)]
    pontos += [(px, py, Z_MEDIO) for px, py in [(890, 410), (1090, 410), (890, 505), (1085, 505), (950, 500), (1040, 500), (1000, 410)]]
    pontos += [(px, py, Z_ALTO) for px, py in [(560, 200), (760, 205), (970, 205), (1110, 205), (1290, 225)]]
    pontos += [(px, py, Z_MEDIO) for px, py in [(520, 445), (700, 435), (1240, 470), (1415, 412), (980, 400)]]
    for (px, py, z) in pontos:
        q = P(px, py)
        lib = rnd.choice(["LIB_Vaso_monstera", "LIB_Vaso_dypsis", "LIB_Vaso_yucca"])
        inst(f"Vaso_{n:03d}", lib, (q[0], q[1], z), rnd.uniform(0, 6.28), col); n += 1
    print("vasos", n)

# ------------------------------------------------------------------ texturas (projeção em caixa, coordenadas de objeto)
ARENA = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Arena Relo\texturas"
GRAT = r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas"

def textura(mnome, arq, escala, tinta=None, forca=0.55, rug=None, relevo=0.25, rug_val=0.85):
    """cor = tinta x imagem (fator 'forca'), projeção em caixa; relevo por bump da própria imagem; rugosidade por mapa"""
    m = bpy.data.materials.get(mnome)
    if not m: return
    nt = m.node_tree; ns = nt.nodes; b = ns.get("Principled BSDF")
    for nn in [x for x in ns if x.type in ('TEX_IMAGE', 'TEX_COORD', 'MAPPING', 'MIX', 'MIX_RGB', 'BUMP', 'RGBTOBW')]: ns.remove(nn)
    caminho = arq if (":" in arq) else TEX + "\\" + arq
    tc = ns.new("ShaderNodeTexCoord"); mp = ns.new("ShaderNodeMapping"); tx = ns.new("ShaderNodeTexImage")
    tx.image = bpy.data.images.load(caminho, check_existing=True); tx.projection = 'BOX'; tx.projection_blend = 0.25
    mp.inputs["Scale"].default_value = (1 / escala,) * 3
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"]); nt.links.new(mp.outputs["Vector"], tx.inputs["Vector"])
    if tinta:
        cor = srgb(tinta)
        mx = ns.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = forca
        nt.links.new(tx.outputs["Color"], mx.inputs[6]); mx.inputs[7].default_value = (*cor, 1)   # imagem x tinta
        nt.links.new(mx.outputs[2], b.inputs["Base Color"]); m.diffuse_color = (*cor, 1)
    else:
        nt.links.new(tx.outputs["Color"], b.inputs["Base Color"])
    bw = ns.new("ShaderNodeRGBToBW"); nt.links.new(tx.outputs["Color"], bw.inputs[0])
    bp = ns.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = relevo; bp.inputs["Distance"].default_value = 0.02
    nt.links.new(bw.outputs[0], bp.inputs["Height"]); nt.links.new(bp.outputs["Normal"], b.inputs["Normal"])
    if rug:
        tr = ns.new("ShaderNodeTexImage"); tr.image = bpy.data.images.load(rug, check_existing=True); tr.image.colorspace_settings.name = 'Non-Color'
        tr.projection = 'BOX'; tr.projection_blend = 0.25; nt.links.new(mp.outputs["Vector"], tr.inputs["Vector"]); nt.links.new(tr.outputs["Color"], b.inputs["Roughness"])
    else:
        b.inputs["Roughness"].default_value = rug_val

def etapa_texturas():
    A, G = ARENA, GRAT
    t139 = G + r"\Tiles139\Tiles139_2K-JPG_Color.jpg"; r139 = G + r"\Tiles139\Tiles139_2K-JPG_Roughness.jpg"
    t141 = G + r"\Tiles141\Tiles141_2K-JPG_Color.jpg"; conc = G + r"\concreto\concreto_cor.jpg"
    textura("LN_asfalto", A + r"\asfalto_cor.jpg", 5.0, "c8c8d0", 0.3, A + r"\asfalto_rugosidade.jpg", 0.35)
    textura("LN_calcada", t139, 2.4, "d8cbb4", 0.6, r139, 0.4)
    textura("LN_piso", t139, 3.0, "e0c9a2", 0.7, r139, 0.4)
    textura("LN_piso_escuro", t139, 2.6, "d9b58a", 0.8, r139, 0.4)
    textura("LN_laje_piso", t141, 4.0, "d9cdb6", 0.6, None, 0.4, 0.8)
    textura("LN_muro", t139, 5.0, "a8916f", 0.9, r139, 0.9)
    textura("LN_muro_claro", conc, 3.0, "fff4e0", 0.7, G + r"\concreto\concreto_rugosidade.jpg", 0.3)
    textura("LN_meiofio", conc, 1.5, "d6d0c4", 0.4, None, 0.3)
    textura("LN_degrau", conc, 1.2, "e6dfd0", 0.45, None, 0.3)
    textura("LN_pilar", A + r"\reboco_cor.jpg", 2.0, "fff6e8", 0.5, None, 0.3)
    textura("LN_Laje_telhado", G + r"\concreto\concreto_cor.jpg", 3.0, "c9bfa8", 0.8, None, 0.3)
    textura("LN_Terracota", t141, 1.2, "d0703f", 0.95, None, 0.4, 0.6)          # piso cerâmico de terraço
    textura("LN_Telha", "telha_ceramica_cor.jpg", 1.4, None, 1.0, None, 0.8, 0.7)
    textura("LN_grama", G + r"\grama\grama_cor.jpg", 3.0, "a6c86a", 0.5, None, 0.3)
    textura("LN_rocha", G + r"\terra\terra_cor.jpg", 4.0, "c2a98a", 0.5, None, 0.6)
    for m in bpy.data.materials:
        if m.name.startswith("LN_Parede_"):
            textura(m.name, A + r"\reboco_pintado_cor.jpg", 2.5, m.name[-6:], 1.0, A + r"\reboco_pintado_rugosidade.jpg", 0.35)
    print("texturas v2 ok")

ETAPAS = {"vegetacao": etapa_vegetacao, "postes": etapa_postes, "lonas": etapa_lonas, "vasos": etapa_vasos, "texturas": etapa_texturas}
