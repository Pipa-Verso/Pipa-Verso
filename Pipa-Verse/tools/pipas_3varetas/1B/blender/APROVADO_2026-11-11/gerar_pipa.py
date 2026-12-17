# 17/10/2026 Cap. 2: pipa REALISTA (lei do Eduardo: proibido low poly). Roda no Blender visível pela fila (bl.sh).
# Pipa de papel de seda brasileira: vareta vertical reta + vareta horizontal arqueada (bambu rachado), linha da armação
# passando nos entalhes das pontas, papel colado na frente com a dobra (aba) virada por trás da linha, amarração de linha no
# cruzamento, cabresto de duas pernas (cruzamento + parte de baixo) e rabiola de tiras de sacola amarradas numa linha.
# Gera 3 pipas para aprovação: A (vermelha e amarela), B (azul) e C (verde e branca, RASGADA: a encomenda do conserto, missão 2.1).
# Medidas: 62 cm de altura, 52 cm de largura, varetas 5 x 2,2 mm, linha 0,8 mm, papel 0,25 mm.
import bpy, bmesh, math, random, os
import numpy as np
from mathutils import Vector, noise

RAIZ = "D:/Pipa Verse/Pipa-Verse"
TEXB = RAIZ + "/Texturas gratuitas/_baixar/ambientcg"
SAIDA = RAIZ + "/cenarios/pipa_realista"
TEXP = SAIDA + "/tex"
os.makedirs(TEXP, exist_ok=True)

# ------------------------------------------------------------------ qualidade (LOD0 = a aprovada; LOD1/LOD2 = mesma pipa, menos vértices, para longe)
QUALIDADES = {
    0: dict(perfil=14, lados_linha=8, papel=96, aneis=40, seg_linha=30, amarra=12, amarra_pts=33, aba=24, tiras=46, tira_nx=14, tira_ny=4, rab_seg=200),
    1: dict(perfil=8, lados_linha=5, papel=32, aneis=14, seg_linha=8, amarra=4, amarra_pts=13, aba=8, tiras=23, tira_nx=6, tira_ny=2, rab_seg=60),
    2: dict(perfil=4, lados_linha=3, papel=10, aneis=4, seg_linha=2, amarra=0, amarra_pts=9, aba=0, tiras=10, tira_nx=2, tira_ny=1, rab_seg=16),
}
Q = QUALIDADES[globals().get("LOD", 0)]

# ------------------------------------------------------------------ cena limpa
if not globals().get("SEM_LIMPAR"):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
    for b in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.curves):
        for x in list(b):
            if x.users == 0: b.remove(x)

# ------------------------------------------------------------------ medidas (metros). Frente da pipa = −Y.
# 17/10 (missão 2.2): formatos e varetas que o jogador escolhe. "classica" + "fina" = a pipa aprovada em 17/10 (mesmas medidas).
#  losango: vareta vertical + horizontal arqueada; raia: hexágono, vertical + 2 diagonais arqueadas cruzando no meio.
FORMATOS = {
    "classica": dict(tipo="losango", ALT=0.62, LARG=0.52, CRUZ=0.42),
    "comprida": dict(tipo="losango", ALT=0.72, LARG=0.46, CRUZ=0.50),
    "raia":     dict(tipo="raia",    ALT=0.64, LARG=0.52, CRUZ=0.32, LADO=0.15),   # LADO: altura das pontas da diagonal (± do meio)
    # 11/11/2026: quadrada brasileira. CRUZ = travessa de baixo (base do retângulo, emenda das folhas), TOPO = travessa de cima
    # (borda de cima da seda), ALT = ponta da vareta vertical (24 % da largura acima da seda: o triângulo aberto)
    "quadrada": dict(tipo="quadrada", ALT=0.69, LARG=0.52, CRUZ=0.177, TOPO=0.565),
}
VARETAS = {"fina": (0.005, 0.0022), "grossa": (0.0065, 0.003)}                     # largura, espessura do bambu rachado
FORMATO = globals().get("FORMATO", "classica"); VARETA = globals().get("VARETA", "fina")
# ETAPA (construção na bancada): "varetas" (cortadas, soltas), "cruz" (amarradas), "armacao" (+linha), "papel" (+papel), "completa"
ETAPA = globals().get("ETAPA", "completa")
_F = FORMATOS[FORMATO]
ALT, LARG, CRUZ = _F["ALT"], _F["LARG"], _F["CRUZ"]      # altura, largura, altura do cruzamento
RAIA = _F["tipo"] == "raia"
QUAD = _F["tipo"] == "quadrada"
TOPO = _F.get("TOPO", ALT)
ARCO = 0.0 if QUAD else (0.045 if ETAPA not in ("varetas", "cruz") else 0.0)   # a linha da armação é que arqueia a horizontal (a quadrada é reta)
VL, VE = VARETAS[VARETA]                # vareta: largura, espessura
RL = 0.0004                             # raio da linha
ENT = 0.006                             # entalhe: a linha passa 6 mm antes da ponta da vareta
YV0 = 0.0003                            # frente da vareta vertical (atrás do papel)
YH0 = YV0 + VE                          # frente da horizontal (amarrada atrás da vertical)

def arco(x): return ARCO * (x / (LARG / 2)) ** 2

# pontos da linha da armação (centro da linha, no entalhe)
T = Vector((0, YV0 + VE / 2, ALT - ENT))
B = Vector((0, YV0 + VE / 2, ENT))
R = Vector((LARG / 2 - ENT, YH0 + VE / 2 + arco(LARG / 2 - ENT), CRUZ))
L = Vector((-(LARG / 2 - ENT), R.y, CRUZ))
X = Vector((0, 0, CRUZ))
# varetas: (ponta a, ponta b, frente y no meio, meia-largura do arco). Cantos = pontas na ordem do contorno.
if RAIA:
    _d = Vector((LARG / 2, 0, _F["LADO"])); MEIA_D = _d.length; _u = _d.normalized()
    def _arco_d(s): return ARCO * (s / MEIA_D) ** 2
    def _ponta(sinal, camada):                                           # ponta da diagonal (no entalhe)
        s = MEIA_D - ENT; p = X + Vector((sinal[0] * _u.x * s, 0, sinal[1] * _u.z * s))
        p.y = YV0 + camada * VE + VE / 2 + _arco_d(s); return p
    UR, LL = _ponta((1, 1), 2), _ponta((-1, -1), 2)                     # diagonal de trás
    LR, UL = _ponta((1, -1), 1), _ponta((-1, 1), 1)                     # diagonal do meio
    CANTOS = [T, UR, LR, B, LL, UL]
    VARETAS_P = [(UL, LR, YV0 + VE, MEIA_D), (UR, LL, YV0 + 2 * VE, MEIA_D)]   # diagonais (a vertical é à parte)
    N_CAMADAS = 3
elif QUAD:
    TL = Vector((-(LARG / 2 - ENT), YH0 + VE / 2, TOPO)); TR = Vector((LARG / 2 - ENT, YH0 + VE / 2, TOPO))
    BL = Vector((-(LARG / 2 - ENT), YH0 + VE / 2, CRUZ)); BR = Vector((LARG / 2 - ENT, YH0 + VE / 2, CRUZ))
    X2 = Vector((0, 0, TOPO))                                            # cruzamento de cima
    # o papel cobre a travessa de cima (a borda de cima da seda passa 4,5 mm acima do eixo dela: de frente a travessa não aparece)
    TLp = TL + Vector((0, 0, VL / 2 + 0.002)); TRp = TR + Vector((0, 0, VL / 2 + 0.002))
    CANTOS = [TLp, TRp, BR, B, BL]                                       # o papel (pentágono)
    LINHA_PTS = [TL, T, TR, BR, B, BL]                                   # a linha da armação: triângulo aberto + lados e bico
    VARETAS_P = [(TL, TR, YH0, LARG / 2), (BL, BR, YH0, LARG / 2)]       # as duas travessas (atrás da vertical)
    N_CAMADAS = 2
else:
    CANTOS = [T, R, B, L]
    VARETAS_P = [(L, R, YH0, LARG / 2)]
    N_CAMADAS = 2
ARESTAS = [(CANTOS[k], CANTOS[(k + 1) % len(CANTOS)]) for k in range(len(CANTOS))]
def frente_vareta(p, vp):
    """(distância no plano até a vareta, y da frente dela ali) para a vareta vp."""
    a, b, y0, meia = vp
    c = Vector(((a.x + b.x) / 2, 0, (a.z + b.z) / 2)); d = Vector((b.x - a.x, 0, b.z - a.z)).normalized()
    q = Vector((p.x - c.x, 0, p.z - c.z)); s = q.dot(d); perp = (q - d * s).length
    return perp, y0 + ARCO * (min(abs(s), meia) / meia) ** 2

# ------------------------------------------------------------------ texturas próprias
def salvar_img(nome, arr, cor=True):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(nome, w, h, alpha=False)
    a = np.ones((h, w, 4), np.float32); a[..., :3] = arr[..., :3] if arr.ndim == 3 else arr[..., None]
    img.pixels.foreach_set(a.ravel())
    img.filepath_raw = f"{TEXP}/{nome}.png"; img.file_format = 'PNG'; img.save()
    if not cor: img.colorspace_settings.name = 'Non-Color'
    return img

def textura_vareta():
    # bambu rachado: fibras longitudinais, faixas mais escuras nas bordas do racho, nós a cada ~32 cm
    rng = np.random.default_rng(7)
    W, H = 128, 2048
    u = np.linspace(0, 1, W)[None, :]; v = np.linspace(0, 1, H)[:, None]
    fib = np.zeros((H, W))
    for f, a in ((3, .5), (9, .3), (23, .2), (61, .12)):
        fase = rng.uniform(0, 6.28, 8)
        fib += a * np.sin(u * f * 6.28 + fase[0] + 0.6 * np.sin(v * 3 + fase[1]))
    fib += 0.25 * rng.standard_normal((1, W)).repeat(H, 0)               # fibras retas ao longo
    fib += 0.06 * rng.standard_normal((H, W))
    fib = (fib - fib.min()) / (fib.max() - fib.min())
    no = np.zeros((H, 1))
    for c in (0.18, 0.64):                                                 # nós (anel mais escuro e saliente)
        no += np.exp(-((v - c) / 0.006) ** 2)
    borda = np.exp(-((u - 0.0) / 0.12) ** 2) + np.exp(-((u - 1.0) / 0.12) ** 2)
    base = np.array([0.80, 0.66, 0.43])
    escura = np.array([0.55, 0.40, 0.22])
    t = np.clip(0.30 * fib + 0.30 * borda + 0.9 * no, 0, 1)[..., None]
    cor = base * (1 - t) + escura * t
    lento = 0.04 * np.sin(v * 5.0 + 1.3)[..., None]                       # variação suave ao longo (nada de faixas)
    cor = cor * (1.0 + lento)
    cor = np.clip(cor, 0, 1) ** 2.2                                        # sRGB → linear (images.new é linear)
    salvar_img("vareta_cor", cor)
    alt = 0.6 * fib + 1.5 * no
    gy, gx = np.gradient(alt)
    n = np.dstack((-gx * 3, -gy * 3, np.ones_like(alt)))
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    salvar_img("vareta_normal", n * 0.5 + 0.5, cor=False)

# texturas realistas: geradas por texturas_pipa.py (foto de bambu, papel de seda, linha, sacola)

# ------------------------------------------------------------------ materiais
def img(caminho, cor=True):
    i = bpy.data.images.load(caminho, check_existing=True)
    if not cor: i.colorspace_settings.name = 'Non-Color'
    return i

def material(nome, cor=None, rug=0.6, tex_cor=None, tex_normal=None, forca_normal=1.0, escala=(1, 1), tex_rug=None, metal=0.0, alfa=False, escala_n=None):
    m = bpy.data.materials.new(nome); m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Roughness"].default_value = rug
    bsdf.inputs["Metallic"].default_value = metal
    uv = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (escala[0], escala[1], 1)
    nt.links.new(uv.outputs["UV"], mp.inputs["Vector"])
    if cor is not None: bsdf.inputs["Base Color"].default_value = (*cor, 1)
    if tex_cor:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = tex_cor
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    if tex_normal:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = tex_normal
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = forca_normal
        mpn = mp
        if escala_n:
            mpn = nt.nodes.new("ShaderNodeMapping"); mpn.inputs["Scale"].default_value = (escala_n[0], escala_n[1], 1)
            nt.links.new(uv.outputs["UV"], mpn.inputs["Vector"])
        nt.links.new(mpn.outputs["Vector"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    if tex_rug:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = tex_rug
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], bsdf.inputs["Roughness"])
    return m

M_VARETA = material("Pipa_vareta", tex_cor=img(f"{TEXP}/vareta_cor.png"), tex_normal=img(f"{TEXP}/vareta_normal.png", False),
                    forca_normal=1.0, tex_rug=img(f"{TEXP}/vareta_rug.png", False))
M_LINHA = material("Pipa_linha", rug=0.88, tex_cor=img(f"{TEXP}/linha_cor.png"), tex_normal=img(f"{TEXP}/linha_normal.png", False), forca_normal=1.0)
N_PAPEL = img(f"{TEXP}/papel_normal.png", False)          # amassado próprio (texturas_pipa.py)
def papel(prefixo):
    # uma textura por pipa (as duas folhas, a sombra das varetas através da seda, cola, vincos); normal = amassado do papel
    return material(prefixo + "_seda", tex_cor=img(f"{TEXP}/papel_{prefixo}_cor.png"), tex_rug=img(f"{TEXP}/papel_{prefixo}_rug.png", False),
                    tex_normal=N_PAPEL, forca_normal=0.6)
def plastico(n):
    nome = f"Pipa_sacola_{n}"
    if nome in bpy.data.materials: return bpy.data.materials[nome]
    return material(nome, rug=0.3, tex_cor=img(f"{TEXP}/sacola_{n}_cor.png"), tex_normal=N_PAPEL, forca_normal=0.7, escala_n=(3, 3))
def uv_papel(x, z): return ((x + LARG / 2 + 0.01) / (LARG + 0.02), z / (ALT + 0.02))   # clássica: (x + 0,27) / 0,54, z / 0,64

# ------------------------------------------------------------------ construtores
def objeto(nome, bm, mat, col, liso=True):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    if liso:
        for p in me.polygons: p.use_smooth = True
    me.materials.append(mat)
    o = bpy.data.objects.new(nome, me); col.objects.link(o)
    return o

def perfil_vareta(n=None):
    n = n or Q["perfil"]
    # retângulo de cantos arredondados (5 x 2,2 mm), como uma vareta raspada à faca
    pts = []; r = VE * 0.45; hw, hh = VL / 2 - r, VE / 2 - r
    for cx, cy, a0 in ((hw, hh, 0), (-hw, hh, 90), (-hw, -hh, 180), (hw, -hh, 270)):
        for k in range(n // 4 + 1):
            a = math.radians(a0 + 90 * k / (n // 4))
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts

def varrer(nome, caminho, larg_dir, prof_dir, perfil, mat, col, v_escala=1.0, fechar=False, uv_u=(0.0, 1.0), afinar=None):
    """Tubo ao longo de 'caminho' (lista de Vector), seção 'perfil' [(a,b)] nos eixos larg_dir/prof_dir (funções do índice)."""
    bm = bmesh.new(); aneis = []; uvl = bm.loops.layers.uv.new("UV")
    comp = [0.0]
    for i in range(1, len(caminho)): comp.append(comp[-1] + (caminho[i] - caminho[i - 1]).length)
    for i, p in enumerate(caminho):
        e1, e2 = larg_dir(i), prof_dir(i)
        s = afinar(comp[i] / comp[-1]) if afinar else 1.0
        aneis.append([bm.verts.new(p + e1 * a * s + e2 * b * s) for a, b in perfil])
    n = len(perfil)
    faixas = range(len(caminho)) if fechar else range(len(caminho) - 1)
    for i in faixas:
        j = (i + 1) % len(caminho)
        for k in range(n):
            k2 = (k + 1) % n
            f = bm.faces.new((aneis[i][k], aneis[i][k2], aneis[j][k2], aneis[j][k]))
            v0 = comp[i] * v_escala; v1 = (comp[j] if j else comp[-1]) * v_escala
            u0 = uv_u[0] + (uv_u[1] - uv_u[0]) * k / n; u1 = uv_u[0] + (uv_u[1] - uv_u[0]) * (k + 1) / n
            for l, (uu, vv) in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))): l[uvl].uv = (uu, vv)
    if not fechar:
        for anel in (aneis[0], aneis[-1]):
            f = bm.faces.new(anel if anel is aneis[-1] else list(reversed(anel)))
            for l in f.loops: l[uvl].uv = (0.5, 0.0)
    bm.normal_update()
    return objeto(nome, bm, mat, col)

def linha_tubo(nome, pts, col, raio=RL, lados=8, mat=None):
    lados = max(3, min(lados, Q["lados_linha"]))
    perfil = [(raio * math.cos(2 * math.pi * k / lados), raio * math.sin(2 * math.pi * k / lados)) for k in range(lados)]
    def base(i):
        a = pts[max(i - 1, 0)]; b = pts[min(i + 1, len(pts) - 1)]
        t = (b - a).normalized(); ref = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
        e1 = t.cross(ref).normalized(); e2 = t.cross(e1).normalized(); return e1, e2
    return varrer(nome, pts, lambda i: base(i)[0], lambda i: base(i)[1], perfil, mat or M_LINHA, col, v_escala=20.0)

def segmento(a, b, n):
    return [a.lerp(b, k / n) for k in range(n + 1)]

# ------------------------------------------------------------------ papel: 4 triângulos (as varetas dividem a pipa)
def y_borda_horizontal(x):
    # frente da vareta horizontal menos 0,3 mm; perto da vertical (|x| < 4 mm) o papel encosta na vertical
    alvo = YH0 + arco(x) - 0.0003
    f = min(1.0, max(0.0, (abs(x) - 0.0015) / 0.0025))
    f = f * f * (3 - 2 * f)
    return (YV0 - 0.0003) * (1 - f) + alvo * f

def dist_borda(p):
    d = 9.0
    for a, b in ARESTAS:
        ab = Vector((b.x - a.x, b.z - a.z)); ap = Vector((p.x - a.x, p.z - a.z))
        t = max(0.0, min(1.0, ap.dot(ab) / ab.length_squared))
        d = min(d, (ap - ab * t).length)
    return d

def y_linha(p):
    # profundidade do centro da linha da armação na borda mais próxima
    melhor, y = 9.0, 0.0
    for a, b in ARESTAS:
        ab = Vector((b.x - a.x, b.z - a.z)); ap = Vector((p.x - a.x, p.z - a.z))
        t = max(0.0, min(1.0, ap.dot(ab) / ab.length_squared)); d = (ap - ab * t).length
        if d < melhor: melhor, y = d, a.y + (b.y - a.y) * t
    return melhor, y

AMARRA_FRENTE = YV0 + VE - (VE + RL * 1.6) - RL                           # frente da amarração do cruzamento
AMARRA_C = YV0 + N_CAMADAS * VE / 2                                        # meio das varetas amarradas (profundidade)
AMARRA_HY = N_CAMADAS * VE / 2 + RL * 1.15                                # (a frente da amarração não muda: YV0 − 2,6 × RL)
def teto(p):
    folga, inc = 0.0003, 0.45
    t1 = (YV0 - folga) + inc * max(0.0, abs(p.x) - (VL / 2 + 0.0008))                       # vareta vertical
    if RAIA or QUAD:
        t2 = 9.0
        for vp in VARETAS_P:                                                               # diagonais / travessas
            perp, yf = frente_vareta(p, vp)
            t2 = min(t2, (yf - folga) + inc * max(0.0, perp - (VL / 2 + 0.0008)))
    else:
        t2 = (YH0 + arco(p.x) - folga) + inc * max(0.0, abs(p.z - CRUZ) - (VL / 2 + 0.0008))   # vareta horizontal
    d, yl = y_linha(p)
    t3 = (yl - RL - folga) + inc * max(0.0, d - (RL + 0.0008))                              # linha da armação
    r = math.hypot(p.x, p.z - CRUZ) if not QUAD else min(math.hypot(p.x, p.z - CRUZ), math.hypot(p.x, p.z - TOPO))
    t4 = (AMARRA_FRENTE - folga) + inc * max(0.0, r - (VL * 0.85 + RL) * (1.8 if RAIA else 1.5))   # amarração (3 varetas na raia)
    return min(t1, t2, t3, t4)

DOBRAS = [(-0.05, 0.30, 0.94, 0.34), (0.08, 0.50, 0.2, -0.98)]           # 2 vincos de pacote (ponto, direção)

def montar_papel(nome, mats, col, n=None, rasgo=None, semente=0):
    n = n or Q["papel"]
    """mats: (cima, baixo). rasgo: função (x,z) -> profundidade do rasgo (>0 = buraco) para a pipa rasgada."""
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UV")
    cache = {}
    random.seed(semente)
    def P(tip, lado, bt, bl):
        # bt = peso da ponta (T/B), bl = peso do lado (L/R), bx = peso do cruzamento
        bx = 1 - bt - bl
        p = tip * bt + lado * bl + X * bx
        yp = (YV0 - 0.0003) * (bt + bx) + (lado.y - RL - 0.0003) * bl         # plano dos três cantos
        s = bl / (bl + bx) if bl + bx > 1e-6 else 0.0                          # posição ao longo da horizontal
        lin = (YV0 - 0.0003) * (1 - s) + (lado.y - RL - 0.0003) * s
        yp += (y_borda_horizontal(lado.x * s) - lin) * (1 - bt)               # segue o arco da vareta
        # distância real (m) até as varetas e até a linha da armação
        dmin = min(abs(p.x), abs(p.z - CRUZ), dist_borda(p))
        f = min(1.0, max(0.0, (dmin - 0.004) / 0.014)); f = f * f * (3 - 2 * f)
        borda = f
        yp += 0.0045 * (27 * bt * bl * bx) * f                                 # papel cede um pouco para trás no meio
        # rugas do papel de seda: grandes (vincos) + finas; nunca para trás perto das varetas
        rug = 0.0009 * noise.noise(Vector((p.x * 9, p.z * 9, semente))) + 0.00035 * noise.noise(Vector((p.x * 40, p.z * 40, semente + 3)))
        vinco = 0.0012 * max(0.0, 1 - abs(noise.noise(Vector((p.x * 4, p.z * 4, semente + 7)))) * 6)
        # vincos retos da dobra do pacote de papel de seda
        for (ax, az, dx_, dz_) in DOBRAS:
            dd = abs((p.x - ax) * dz_ - (p.z - az) * dx_)
            vinco += 0.0011 * math.exp(-(dd / 0.0045) ** 2)
        yp += (rug + vinco) * borda
        # o papel fica SEMPRE na frente das varetas, da linha e da amarração: 'teto' = o mais para trás que ele pode ir
        # neste ponto (0,3 mm na frente de cada peça), e ele desce suave pelos lados (como papel colado por cima)
        yp = min(yp, teto(p))
        return Vector((p.x, yp, p.z))
    for tip, lado, mat in ((T, L, 0), (T, R, 0), (B, L, 1), (B, R, 1)):
        vs = {}
        for i in range(n + 1):
            for j in range(n + 1 - i):
                bt, bl = i / n, j / n
                p = P(tip, lado, bt, bl)
                key = (round(p.x, 6), round(p.z, 6))
                if key not in cache: cache[key] = bm.verts.new(p)
                vs[(i, j)] = cache[key]
        def fazer(a, b, c):
            pa, pb, pc = a.co, b.co, c.co
            cen = (pa + pb + pc) / 3
            if rasgo and rasgo(cen.x, cen.z) > 0: return
            # orienta a face para a frente (−Y)
            nrm = (pb - pa).cross(pc - pa)
            f = bm.faces.new((a, b, c) if nrm.y < 0 else (a, c, b))
            f.material_index = mat
            for l in f.loops: l[uvl].uv = uv_papel(l.vert.co.x, l.vert.co.z)
        for i in range(n):
            for j in range(n - i):
                fazer(vs[(i, j)], vs[(i + 1, j)], vs[(i, j + 1)])
                if i + j < n - 1: fazer(vs[(i + 1, j)], vs[(i + 1, j + 1)], vs[(i, j + 1)])
    for v in [v for v in bm.verts if not v.link_faces]: bm.verts.remove(v)
    bm.normal_update()
    o = objeto(nome, bm, mats[0], col)
    o.data.materials.append(mats[1])
    return o

def montar_papel_raia(nome, mats, col, n=None, semente=0):
    """Papel da raia: 6 triângulos (canto, canto seguinte, cruzamento), mesmo papel da clássica (rugas, vincos, bojo, sempre
    na frente das varetas); a folha de cima e a de baixo se encontram em z = CRUZ (corte reto, como as duas folhas coladas)."""
    n = n or Q["papel"]
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UV")
    cache = {}
    yX = YV0 - 0.0003
    info = []                                                           # (canto, y do papel no canto, vareta ou None)
    for k, C in enumerate(CANTOS):
        if abs(C.x) < 1e-6: info.append((C, yX, None))                  # cantos na vertical (T, B)
        else: info.append((C, C.y - RL - 0.0003, next(vp for vp in VARETAS_P if (vp[0] - C).length < 0.006 or (vp[1] - C).length < 0.006)))
    def corr(k, t):
        C, yc, vp = info[k]
        if vp is None: return 0.0
        s = t * math.hypot(C.x - X.x, C.z - X.z)
        return (vp[2] + ARCO * (min(s, vp[3]) / vp[3]) ** 2 - 0.0003) - ((1 - t) * yX + t * yc)
    def P(ki, kj, wi, wj):
        wx = 1 - wi - wj
        Ci, yi, _ = info[ki]; Cj, yj, _ = info[kj]
        p = Vector((Ci.x * wi + Cj.x * wj + X.x * wx, 0, Ci.z * wi + Cj.z * wj + X.z * wx))
        yp = yX * wx + yi * wi + yj * wj
        ti = wi / (wi + wx) if wi + wx > 1e-6 else 0.0; tj = wj / (wj + wx) if wj + wx > 1e-6 else 0.0
        yp += corr(ki, ti) * (1 - wj) + corr(kj, tj) * (1 - wi)          # segue o arco das diagonais
        dmin = min(abs(p.x), dist_borda(p), *(frente_vareta(p, vp)[0] for vp in VARETAS_P))
        f = min(1.0, max(0.0, (dmin - 0.004) / 0.014)); f = f * f * (3 - 2 * f)
        yp += 0.0045 * (27 * wi * wj * wx) * f
        rug = 0.0009 * noise.noise(Vector((p.x * 9, p.z * 9, semente))) + 0.00035 * noise.noise(Vector((p.x * 40, p.z * 40, semente + 3)))
        vinco = 0.0012 * max(0.0, 1 - abs(noise.noise(Vector((p.x * 4, p.z * 4, semente + 7)))) * 6)
        for (ax, az, dx_, dz_) in DOBRAS:
            dd = abs((p.x - ax) * dz_ - (p.z - az) * dx_)
            vinco += 0.0011 * math.exp(-(dd / 0.0045) ** 2)
        yp += (rug + vinco) * f
        return Vector((p.x, min(yp, teto(p)), p.z))
    for ki in range(len(CANTOS)):
        kj = (ki + 1) % len(CANTOS); vs = {}
        for i in range(n + 1):
            for j in range(n + 1 - i):
                p = P(ki, kj, i / n, j / n)
                key = (round(p.x, 6), round(p.z, 6))
                if key not in cache: cache[key] = bm.verts.new(p)
                vs[(i, j)] = cache[key]
        def fazer(a, b, c):
            if len({a, b, c}) < 3: return
            nrm = (b.co - a.co).cross(c.co - a.co)
            bm.faces.new((a, b, c) if nrm.y < 0 else (a, c, b))
        for i in range(n):
            for j in range(n - i):
                fazer(vs[(i, j)], vs[(i + 1, j)], vs[(i, j + 1)])
                if i + j < n - 1: fazer(vs[(i + 1, j)], vs[(i + 1, j + 1)], vs[(i, j + 1)])
    for v in [v for v in bm.verts if not v.link_faces]: bm.verts.remove(v)
    # emenda das duas folhas em z = CRUZ
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, CRUZ), plane_no=(0, 0, 1))
    # o corte cria triângulos finíssimos perto dos vértices da grade (brilham como pontinhos): junta o que está a < 0,5 mm
    bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if abs(v.co.z - CRUZ) < 0.0006], dist=0.0005)
    for v in bm.verts:
        if abs(v.co.z - CRUZ) < 0.0006: v.co.z = CRUZ                   # emenda reta
    bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges[:])
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    for f in bm.faces:
        f.material_index = 0 if min(v.co.z for v in f.verts) >= CRUZ - 1e-6 else 1   # folha de cima só acima da emenda
        for l in f.loops: l[uvl].uv = uv_papel(l.vert.co.x, l.vert.co.z)
    bm.normal_update()
    o = objeto(nome, bm, mats[0], col)
    o.data.materials.append(mats[1])
    return o

# ------------------------------------------------------------------ uma pipa completa
def pipa(prefixo, cor_cima, cor_baixo, cores_rabiola, deslocamento, rasgada=False, semente=1, cabresto_deitado=False):
    col = bpy.data.collections.new(prefixo); bpy.context.scene.collection.children.link(col)
    perf = perfil_vareta()
    # vareta vertical (reta, um tiquinho torta como bambu de verdade)
    NA = Q["aneis"]
    cam = [Vector((0.0006 * math.sin(k / NA * 3.1 + semente), YV0 + VE / 2, ALT * k / NA)) for k in range(NA + 1)]
    varrer(prefixo + "_vareta_vertical", cam, lambda i: Vector((1, 0, 0)), lambda i: Vector((0, -1, 0)), perf, M_VARETA, col,
           v_escala=1 / 0.75, uv_u=(0.1, 0.9))
    if QUAD:
        # quadrada: duas travessas retas atrás da vertical (a de cima na borda de cima da seda, a de baixo na base do retângulo)
        for nt, zt in (("cima", TOPO), ("baixo", CRUZ)):
            camh = [Vector((x, YH0 + VE / 2, zt + 0.0004 * math.sin(x * 30 + semente + len(nt)))) for x in np.linspace(-LARG / 2, LARG / 2, int(NA * 1.5) + 1)]
            varrer(f"{prefixo}_vareta_travessa_{nt}", camh, lambda i: Vector((0, 0, 1)), lambda i: Vector((0, -1, 0)), perf, M_VARETA, col,
                   v_escala=1 / 0.75, uv_u=(0.1, 0.9))
    elif not RAIA:
        # vareta horizontal arqueada (atrás da vertical)
        camh = [Vector((x, YH0 + VE / 2 + arco(x), CRUZ + 0.0004 * math.sin(x * 30 + semente))) for x in np.linspace(-LARG / 2, LARG / 2, int(NA * 1.5) + 1)]
        def prof_h(i):
            # espessura perpendicular à vareta no plano do arco (para a frente = −Y no meio)
            a = camh[max(i - 1, 0)]; b = camh[min(i + 1, len(camh) - 1)]; t = (b - a).normalized()
            return Vector((t.y, -t.x, 0)).normalized()
        varrer(prefixo + "_vareta_horizontal", camh, lambda i: Vector((0, 0, 1)), prof_h, perf, M_VARETA, col,
               v_escala=1 / 0.75, uv_u=(0.1, 0.9))
    else:
        # raia: as duas diagonais arqueadas (uma atrás da outra, atrás da vertical)
        for nd, (a_, b_, y0, meia) in enumerate(VARETAS_P):
            dpl = Vector((b_.x - a_.x, 0, b_.z - a_.z)).normalized(); lp = Vector((-dpl.z, 0, dpl.x))
            cam_d = []
            for s in np.linspace(-meia, meia, int(NA * 1.5) + 1):
                q = X + dpl * s; q.y = y0 + VE / 2 + ARCO * (abs(s) / meia) ** 2
                cam_d.append(q + lp * 0.0004 * math.sin(s * 30 + semente + nd))
            def prof_d(i, cam_d=cam_d, lp=lp):
                a = cam_d[max(i - 1, 0)]; b = cam_d[min(i + 1, len(cam_d) - 1)]; t = (b - a).normalized()
                return t.cross(lp).normalized()
            varrer(f"{prefixo}_vareta_diagonal_{nd}", cam_d, lambda i, lp=lp: lp, prof_d, perf, M_VARETA, col,
                   v_escala=1 / 0.75, uv_u=(0.1, 0.9))
    if ETAPA == "varetas":
        # cortadas e soltas na bancada: cada vareta deitada (ao longo de X), lado a lado, 4 cm uma da outra
        for k, o in enumerate([o for o in col.objects if "_vareta_" in o.name]):
            me = o.data; cs = [v.co.copy() for v in me.vertices]
            c0 = sum(cs, Vector()) / len(cs)
            pts = [(v - c0) for v in cs]
            # eixo da vareta = direção de maior extensão no plano XZ
            eixo = max((Vector((1, 0, 0)), Vector((0, 0, 1)), Vector((1, 0, 1)).normalized(), Vector((1, 0, -1)).normalized(),
                        Vector((1, 0, 0.577)).normalized(), Vector((1, 0, -0.577)).normalized()),
                       key=lambda e: max(abs(p.dot(e)) for p in pts))
            if RAIA and "diagonal" in o.name:
                a_, b_ = VARETAS_P[int(o.name[-1])][:2]; eixo = Vector((b_.x - a_.x, 0, b_.z - a_.z)).normalized()
            ang = math.atan2(eixo.z, eixo.x)
            from mathutils import Matrix
            M = Matrix.Translation(Vector((0, 0, 0.30 + 0.04 * k))) @ Matrix.Rotation(ang, 4, 'Y') @ Matrix.Translation(-c0)
            me.transform(M); me.update()
        for o in col.objects: o.location += Vector(deslocamento)
        return col
    # amarração no cruzamento: 12 voltas em X bem apertadas em volta das varetas (cada volta um pouco deslocada)
    rv = random.Random(semente)
    if RAIA:
        angs = sorted(math.atan2(vp[1].z - vp[0].z, vp[1].x - vp[0].x) % math.pi for vp in VARETAS_P) + [math.pi / 2]
        angs.sort(); BIS = [(angs[k] + (angs[(k + 1) % 3] + (math.pi if k == 2 else 0))) / 2 for k in range(3)]
        DIRS = [Vector((math.cos(a), 0, math.sin(a))) for a in BIS]
    for v in range(Q["amarra"] * (2 if QUAD else 1)):
        XC = (X2 if v >= Q["amarra"] else X) if QUAD else X
        if RAIA:
            d = DIRS[v % 3]; off = ((v // 3) - 1.5) * 0.0008 + rv.uniform(-0.0002, 0.0002)
        else:
            d = Vector((1, 0, 1)).normalized() if v % 2 == 0 else Vector((-1, 0, 1)).normalized()
            off = ((v // 2) - 2.5) * 0.0008 + rv.uniform(-0.0002, 0.0002)
        o2 = d.cross(Vector((0, 1, 0))).normalized()
        c = XC + Vector((0, AMARRA_C, 0)) + o2 * off
        hx, hy = VL * 0.78 + RL, AMARRA_HY
        anel = []
        for a in np.linspace(0, 2 * math.pi, Q["amarra_pts"]):
            ca, sa = math.cos(a), math.sin(a)
            anel.append(c + d * (math.copysign(abs(ca) ** 0.22, ca) * hx) + Vector((0, 1, 0)) * (math.copysign(abs(sa) ** 0.22, sa) * hy))
        linha_tubo(f"{prefixo}_amarracao_{v:02d}", anel, col, lados=6)
    if ETAPA == "cruz":
        for o in col.objects: o.location += Vector(deslocamento)
        return col
    # linha da armação: passa por todas as pontas (fechada), com uma volta no entalhe de cada ponta
    contorno = []
    _pts = LINHA_PTS if QUAD else CANTOS
    for k_ in range(len(_pts)): contorno += segmento(_pts[k_], _pts[(k_ + 1) % len(_pts)], Q["seg_linha"])[:-1]
    linha_tubo(prefixo + "_linha_armacao", contorno + [contorno[0]], col)
    for k, p in enumerate(LINHA_PTS if QUAD else CANTOS):
        # nó no entalhe: 3 voltas de linha em volta da ponta da vareta (eixo = a vareta, para fora)
        eixo = Vector((p.x - X.x, 0, p.z - X.z)).normalized()
        if QUAD: eixo = Vector((math.copysign(1, p.x), 0, 0)) if abs(p.x) > 0.01 else Vector((0, 0, 1 if p.z > CRUZ else -1))
        e1 = Vector((-eixo.z, 0, eixo.x)); e2 = Vector((0, 1, 0))
        if e1.x + e1.z < 0: e1 = -e1                                    # mesmo sentido de volta da clássica aprovada
        for v in range(3):
            c = p + eixo * (v - 1) * RL * 2.2
            anel = [c + e1 * math.cos(a) * (VL / 2 + RL) * 1.05 + e2 * math.sin(a) * (VE / 2 + RL) * 1.15
                    for a in np.linspace(0, 2 * math.pi, 17)]
            linha_tubo(f"{prefixo}_no_{k}_{v}", anel, col, lados=6)
    if ETAPA == "armacao":
        for o in col.objects: o.location += Vector(deslocamento)
        return col
    # papel (com o rasgo na pipa C) e a aba dobrada por trás da linha
    rasgo = None
    if rasgada:
        def rasgo(x, z):
            # rasgo em L no quadrante de baixo à direita, com borda serrilhada de papel de seda
            cx, cz = 0.10, 0.25
            d1 = abs((z - cz) - 0.55 * (x - cx)) - 0.006 - 0.004 * noise.noise(Vector((x * 80, z * 80, 2)))
            dentro1 = d1 < 0 and -0.085 < (x - cx) < 0.06
            d2 = abs((x - cx - 0.055)) - 0.005 - 0.003 * noise.noise(Vector((x * 90, z * 90, 5)))
            dentro2 = d2 < 0 and -0.07 < (z - cz) < 0.03
            return 1 if (dentro1 or dentro2) else 0
    m_seda = papel(prefixo)
    mats_p = m_seda if isinstance(m_seda, tuple) else (m_seda, m_seda)     # (cima, baixo); na exportação são 2 materiais tingíveis
    if RAIA or QUAD: pap = montar_papel_raia(prefixo + "_papel", mats_p, col, semente=semente)
    else: pap = montar_papel(prefixo + "_papel", mats_p, col, rasgo=None, semente=semente)
    if rasgada:
        # rasgo em L: contorno com serrilhado de 0,5–2 mm (fibras do papel), recortado por boolean
        cx, cz = 0.10, 0.25
        def contorno_rasgo():
            pts = []
            a = Vector((cx - 0.085, cz - 0.047)); b = Vector((cx + 0.055, cz + 0.030)); c2 = Vector((cx + 0.058, cz - 0.07))
            def lado(p0, p1, larg, sem):
                n = int((p1 - p0).length / 0.0012)
                d = (p1 - p0).normalized(); nrm = Vector((-d.y, d.x))
                ida, volta = [], []
                for k in range(n + 1):
                    t = k / n; p = p0.lerp(p1, t)
                    w = larg * math.sin(math.pi * min(1, t * 1.15)) ** 0.6 + 0.0002
                    j1 = 0.0012 * noise.noise(Vector((t * 40, sem, 0))) + 0.0006 * random.uniform(-1, 1)
                    j2 = 0.0012 * noise.noise(Vector((t * 40, sem + 9, 0))) + 0.0006 * random.uniform(-1, 1)
                    ida.append(p + nrm * (w + j1)); volta.append(p - nrm * (w + j2))
                return ida, volta
            i1, v1 = lado(a, b, 0.0035, 1); i2, v2 = lado(b, c2, 0.003, 4)
            return i1 + i2[1:] + list(reversed(v2))[:-1] + list(reversed(v1))
        poly = contorno_rasgo()
        # sem boolean (deixava o papel listrado no render): subdivide o papel perto do rasgo (malha de ~1 mm),
        # tira as faces de dentro do contorno serrilhado e encaixa a borda no contorno
        from mathutils.geometry import intersect_point_line
        def dentro_poly(px, pz):
            c = False; n = len(poly)
            for k in range(n):
                a1, b1 = poly[k], poly[(k + 1) % n]
                if (a1.y > pz) != (b1.y > pz) and px < (b1.x - a1.x) * (pz - a1.y) / (b1.y - a1.y + 1e-12) + a1.x: c = not c
            return c
        def perto_poly(px, pz):
            melhor, ponto = 9.0, None
            for k in range(len(poly)):
                a1, b1 = poly[k], poly[(k + 1) % len(poly)]
                q, t = intersect_point_line(Vector((px, pz, 0)), a1.to_3d(), b1.to_3d())
                t = max(0.0, min(1.0, t)); q = a1.to_3d().lerp(b1.to_3d(), t)
                d = (q - Vector((px, pz, 0))).length
                if d < melhor: melhor, ponto = d, q
            return melhor, ponto
        cx0 = sum(p.x for p in poly) / len(poly); cz0 = sum(p.y for p in poly) / len(poly)
        bm = bmesh.new(); bm.from_mesh(pap.data)
        for _ in range(2):
            alvo = [f for f in bm.faces if perto_poly(f.calc_center_median().x, f.calc_center_median().z)[0] < 0.012]
            arestas = list({e for f in alvo for e in f.edges})
            bmesh.ops.subdivide_edges(bm, edges=arestas, cuts=1, use_grid_fill=True)
            bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
        fora = [f for f in bm.faces if dentro_poly(f.calc_center_median().x, f.calc_center_median().z)]
        bmesh.ops.delete(bm, geom=fora, context='FACES')
        borda = [v for v in bm.verts if v.is_boundary and math.hypot(v.co.x - cx0, v.co.z - cz0) < 0.12 and dist_borda(v.co) > 0.01]
        for v in borda:
            d, q = perto_poly(v.co.x, v.co.z)
            if d < 0.004: v.co.x, v.co.z = q.x, q.y
        uvl = bm.loops.layers.uv.active
        for f in bm.faces:
            for l in f.loops: l[uvl].uv = uv_papel(l.vert.co.x, l.vert.co.z)
        bm.normal_update(); bm.to_mesh(pap.data); bm.free()
        for pg in pap.data.polygons: pg.use_smooth = True
        # as pontas do papel rasgado viram para a frente (papel de seda enrola)
        cx, cz = 0.10, 0.25
        for v in pap.data.vertices:
            # distância até a linha do rasgo: quanto mais perto, mais a aba de papel levanta (enrola)
            q = Vector((v.co.x - cx, v.co.z - cz))
            d1 = abs(q.y - 0.55 * q.x) / math.hypot(1, 0.55) if -0.085 < q.x < 0.058 else 9
            d2 = abs(q.x - 0.056) if -0.07 < q.y < 0.03 else 9
            d = min(d1, d2)
            if d < 0.025 and dist_borda(Vector((v.co.x, 0, v.co.z))) > 0.01 and abs(v.co.x) > 0.006 and abs(v.co.z - CRUZ) > 0.006:
                lado = 1 if (q.y - 0.55 * q.x) > 0 else -1
                v.co.y -= 0.009 * (1 - d / 0.025) ** 2 * (1.0 if lado > 0 else 0.55)
    s = pap.modifiers.new("espessura", 'SOLIDIFY'); s.thickness = 0.00025; s.offset = 1.0   # cresce para a frente (−Y)
    # aba: 14 mm por trás da linha, cortada 25 mm antes das pontas (como se faz de verdade)
    for k, (a, b) in enumerate(ARESTAS):
        bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UV")
        comp = (b - a).length; t = (b - a).normalized()
        dentro = (X - (a + b) / 2); dentro = (dentro - t * dentro.dot(t)); dentro.y = 0; dentro.normalize()
        fora = -dentro
        linhas = []
        NAB = Q["aba"]
        if NAB == 0 or (QUAD and k == 0): continue                    # quadrada: na borda de cima a seda fica na frente da travessa
        for i in range(NAB + 1):
            s0 = 0.025 + (comp - 0.05) * i / NAB
            c = a + t * s0
            noz = 0.0006 * noise.noise(Vector((s0 * 60, k, semente)))
            fileira = [c + fora * 0.0002 + Vector((0, -RL - 0.0004, 0)),            # sai da frente do papel
                       c + fora * (RL + 0.0005) + Vector((0, 0, 0)),                # contorna a linha
                       c + Vector((0, RL + 0.0005, 0)),                             # por trás da linha
                       c + dentro * 0.007 + Vector((0, RL + 0.0007 + noz, 0)),
                       c + dentro * 0.014 + Vector((0, RL + 0.0006 + noz, 0))]
            linhas.append([bm.verts.new(p) for p in fileira])
        for i in range(NAB):
            for j in range(4):
                f = bm.faces.new((linhas[i][j], linhas[i + 1][j], linhas[i + 1][j + 1], linhas[i][j + 1]))
                f.material_index = (0 if k in (0, 3) else 1) if not (RAIA or QUAD) else (0 if f.calc_center_median().z > CRUZ else 1)
                for l in f.loops: l[uvl].uv = uv_papel(l.vert.co.x, l.vert.co.z)
        bm.normal_update()
        ab = objeto(f"{prefixo}_aba_{k}", bm, pap.data.materials[0], col)
        ab.data.materials.append(pap.data.materials[1])
        ab.modifiers.new("espessura", 'SOLIDIFY').thickness = 0.00025
    if ETAPA == "papel":
        for o in col.objects: o.location += Vector(deslocamento)
        return col
    # cabresto: duas pernas (cruzamento e 12 cm da ponta de baixo) até o nó da frente
    K = Vector((0.0, -0.27, CRUZ - 0.07))
    if cabresto_deitado:
        # pipa largada deitada (encomenda do conserto): o cabresto caiu em cima do papel — cada ponto encostado na frente do papel
        from mathutils.bvhtree import BVHTree
        dg = bpy.context.evaluated_depsgraph_get(); bvh = BVHTree.FromObject(pap, dg)
        # rasgada (clássica): o nó onde caiu na 2.1; formatos da 2.2: longe das varetas (5 cm da vertical, 11 cm abaixo do cruzamento)
        K = Vector((0.07, 0.0, 0.29)) if rasgada else Vector((0.05, 0.0, CRUZ - 0.11))
        hk = bvh.ray_cast(Vector((K.x, -0.3, K.z)), Vector((0, 1, 0)))
        if hk[0] is not None: K.y = hk[0].y - 0.0019                       # o nó (raio 1,2 mm) encostado na frente do papel, sem entrar
    if QUAD and not cabresto_deitado: K = Vector((0.0, -0.27, (TOPO + CRUZ) / 2 - 0.05))
    for nome, a in ((("cima", X2 + Vector((0, -0.0012, 0))), ("baixo", Vector((0, -0.0012, CRUZ * 0.55)))) if QUAD else
                    (("cima", X + Vector((0, -0.0012, 0))), ("baixo", Vector((0, -0.0012, 0.12))))):
        pts = [a.lerp(K, k / 20) + Vector((0.0015 * math.sin(k / 20 * math.pi), 0, -0.004 * math.sin(k / 20 * math.pi))) for k in range(21)]
        if cabresto_deitado:
            yant = a.y
            for i, q in enumerate(pts):
                if i == 0: continue
                h = bvh.ray_cast(Vector((q.x + 0.012 * math.sin(i * 0.7), -0.3, q.z)), Vector((0, 1, 0)))
                yant = (h[0].y - RL - 0.0003) if h[0] is not None else yant
                pts[i] = Vector((q.x + 0.012 * math.sin(i * 0.7), yant, q.z))
        linha_tubo(f"{prefixo}_cabresto_{nome}", pts, col)
    nk = [K + Vector((math.cos(a) * 0.0018, math.sin(a) * 0.0012, math.sin(a * 2) * 0.0008)) for a in np.linspace(0, 2 * math.pi, 13)]
    linha_tubo(f"{prefixo}_cabresto_no", nk, col, raio=RL * 1.3)
    # rabiola: linha de 1,8 m saindo da ponta de baixo, com tiras de sacola amarradas a cada 12 cm
    comp_r = 2.0; nr = Q["rab_seg"]
    cam_r = []
    for k in range(nr + 1):
        s0 = k / nr
        cam_r.append(Vector((0.05 * math.sin(s0 * 5.0 + semente) * s0, 0.03 * math.sin(s0 * 3.0) * s0 + YV0 + VE / 2, ENT - comp_r * s0)))
    linha_tubo(prefixo + "_rabiola_linha", cam_r, col)
    NT = Q["tiras"]
    for k in range(NT):
        s0 = (k + 1) * (1.93 / NT) / comp_r
        i = int(s0 * nr); c = cam_r[i]
        t = (cam_r[min(i + 1, nr)] - cam_r[max(i - 1, 0)]).normalized()
        giro = random.uniform(0, math.pi)
        lado = Vector((math.cos(giro), math.sin(giro), 0)); lado = (lado - t * lado.dot(t)).normalized()
        cima = t.cross(lado).normalized()
        bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UV")
        nx, ny = Q["tira_nx"], Q["tira_ny"]; grade = []
        for a in range(nx + 1):
            ua = a / nx * 2 - 1                                   # −1..1 ao longo da tira (atravessa a linha)
            larg = 0.034 * (0.18 + 0.82 * abs(ua) ** 0.6)         # franzida no nó
            fil = []
            for b in range(ny + 1):
                vb = b / ny - 0.5
                p = c + lado * (ua * 0.065) + t * (vb * larg)
                p += t * (-0.012 * ua * ua)                       # as pontas caem com o peso
                p += cima * (0.004 * noise.noise(Vector((ua * 6, vb * 6, k + semente))) + 0.006 * ua * math.sin(vb * 3))
                fil.append(bm.verts.new(p))
            grade.append(fil)
        for a in range(nx):
            for b in range(ny):
                f = bm.faces.new((grade[a][b], grade[a + 1][b], grade[a + 1][b + 1], grade[a][b + 1]))
                for l, (uu, vv) in zip(f.loops, ((a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1))): l[uvl].uv = (uu / nx, vv / ny * 0.4)
        bm.normal_update()
        cor = cores_rabiola[k % len(cores_rabiola)]
        tira = objeto(f"{prefixo}_rabiola_tira_{k:02d}", bm, plastico(cor), col)
        tira.modifiers.new("espessura", 'SOLIDIFY').thickness = 0.0003
        no = [c + lado * math.cos(a) * 0.0028 + cima * math.sin(a) * 0.0028 for a in np.linspace(0, 2 * math.pi, 13)]
        linha_tubo(f"{prefixo}_rabiola_no_{k:02d}", no, col, raio=RL * 1.2, lados=6)
    for o in col.objects: o.location += Vector(deslocamento)
    return col

if globals().get("MODO") == "exportar":
    raise SystemExit   # exportar_pipa.py usa só as funções acima
# 11/11/2026 (1B): quadrada para aprovação — A vermelha e amarela (como a aprovada de 17/10) e C rasgada (encomenda da 2.1)
pipa("PipaA_quadrada", None, None, [0, 1, 2], (-0.45, 0, 1.9), semente=1)
pipa("PipaC_rasgada_quadrada", None, None, [4, 2, 5], (0.45, 0, 1.9), rasgada=True, semente=3)
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
def dentro(x, z, m=0.012):
    pol = [(c.x, c.z) for c in CANTOS]
    for k in range(len(pol)):
        ax, az = pol[k]; bx, bz = pol[(k + 1) % len(pol)]
        nx, nz = (bz - az), -(bx - ax); l = math.hypot(nx, nz)
        if ((x - ax) * nx + (z - az) * nz) / l < m: return False
    return True
assert dentro(0, 0.3)
falhas = {}
for nome_p, dx in (("PipaA_quadrada", -0.45), ("PipaC_rasgada_quadrada", 0.45)):
    n_ok = n_tot = 0
    for ix in range(-130, 131):
        for iz in range(0, 351):
            x, z = ix * 0.002, iz * 0.002
            if not dentro(x, z): continue
            org = Vector((dx + x, -0.2, 1.9 + z))
            for _ in range(3):
                ok, loc, nr, i, o, m = sc.ray_cast(dg, org, Vector((0, 1, 0)))
                if not ok or "cabresto" not in o.name: break
                org = loc + Vector((0, 0.0005, 0))
            if not ok: continue
            n_tot += 1
            if "_papel" in o.name or ("rasgada" in nome_p and math.hypot(x - 0.10, z - 0.25) < 0.1): n_ok += 1
            else: falhas.setdefault(nome_p, {}).setdefault(o.name, 0); falhas[nome_p][o.name] += 1
    print(f"conferidor {nome_p}: {n_tot} raios, papel na frente em {n_ok}")
print("FALHAS (peça na frente do papel):", falhas if falhas else "nenhuma")
tris = 0
for o in bpy.data.objects:
    if o.type == 'MESH':
        e = o.evaluated_get(dg); me = e.to_mesh(); tris += sum(len(p.vertices) - 2 for p in me.polygons); e.to_mesh_clear()
print("triângulos (2 pipas):", tris)
bpy.ops.wm.save_as_mainfile(filepath=SAIDA + "/Pipa_Quadrada_PARA_APROVAR_2026-11-11.blend")
print("salvo")
