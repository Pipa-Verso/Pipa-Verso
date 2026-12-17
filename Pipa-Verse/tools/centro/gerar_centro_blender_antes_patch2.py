# Gerador do Centro Reelo (roda DENTRO do Blender aberto, via tools/bl.sh + runner que define ETAPAS).
# Lê tools/centro/planta_centro.json (ruas, canteiros, torres) e constrói o mapa por objeto:
#   Centro > Chao | Ruas | Sinalizacao | Calcadas | Canteiros | Arvores | Quadras > Quadra_n > Predio_* (Empty) > peças
import bpy, json, math, random, os
import numpy as np
from mathutils import Vector

PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\centro"
P = json.load(open(os.path.join(PASTA, "planta_centro.json"), encoding="utf-8"))
LIM = P["limites"]
ETAPAS = globals().get("ETAPAS", ["chao", "ruas", "sinalizacao", "calcadas", "canteiros", "quadras", "arvores"])
SEMENTE = globals().get("SEMENTE", 7)
random.seed(SEMENTE)

CALCADA = 3.2      # largura da calçada (m) entre a rua e a fachada
ALT_CALCADA = 0.15
H_TERREO, H_PISO, H_PLATIBANDA = 4.2, 3.0, 1.0

# ---------------------------------------------------------------- utilidades
def col(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome)
        (pai or bpy.context.scene.collection).children.link(c)
    return c

def mat(nome, rgb, rough=0.85, metal=0.0, alpha=1.0, emis=0.0):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*rgb, 1)
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    bsdf.inputs["Alpha"].default_value = alpha
    m.diffuse_color = (*rgb, alpha); m.roughness = rough; m.metallic = metal
    if alpha < 1: m.surface_render_method = 'BLENDED'
    return m

def hexc(h):
    h = h.lstrip("#"); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))

class Malha:
    """Acumula vértices/faces com índice de material e vira um objeto."""
    def __init__(self):
        self.V, self.F, self.M = [], [], []
    def quad(self, a, b, c, d, mi):
        n = len(self.V); self.V += [a, b, c, d]; self.F.append((n, n + 1, n + 2, n + 3)); self.M.append(mi)
    def tri(self, a, b, c, mi):
        n = len(self.V); self.V += [a, b, c]; self.F.append((n, n + 1, n + 2)); self.M.append(mi)
    def box(self, x0, x1, y0, y1, z0, z1, mi, topo=True, fundo=False):
        v = lambda x, y, z: (x, y, z)
        self.quad(v(x0, y0, z0), v(x1, y0, z0), v(x1, y0, z1), v(x0, y0, z1), mi)   # sul  (normal -y)
        self.quad(v(x1, y1, z0), v(x0, y1, z0), v(x0, y1, z1), v(x1, y1, z1), mi)   # norte
        self.quad(v(x0, y1, z0), v(x0, y0, z0), v(x0, y0, z1), v(x0, y1, z1), mi)   # oeste
        self.quad(v(x1, y0, z0), v(x1, y1, z0), v(x1, y1, z1), v(x1, y0, z1), mi)   # leste
        if topo: self.quad(v(x0, y0, z1), v(x1, y0, z1), v(x1, y1, z1), v(x0, y1, z1), mi)
        if fundo: self.quad(v(x0, y1, z0), v(x1, y1, z0), v(x1, y0, z0), v(x0, y0, z0), mi)
    def quad_z(self, x0, x1, y0, y1, z, mi):
        self.quad((x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z), mi)
    def cil(self, cx, cy, z0, z1, r0, r1, n, mi, topo=True, fundo=False, fase=0.0, lean=(0, 0)):
        base = [(cx + r0 * math.cos(fase + 2 * math.pi * i / n), cy + r0 * math.sin(fase + 2 * math.pi * i / n), z0) for i in range(n)]
        top = [(cx + lean[0] + r1 * math.cos(fase + 2 * math.pi * i / n), cy + lean[1] + r1 * math.sin(fase + 2 * math.pi * i / n), z1) for i in range(n)]
        for i in range(n):
            j = (i + 1) % n
            self.quad(base[i], base[j], top[j], top[i], mi)
        if topo:
            k = len(self.V); self.V += top; self.F.append(tuple(range(k, k + n))); self.M.append(mi)
        if fundo:
            k = len(self.V); self.V += base[::-1]; self.F.append(tuple(range(k, k + n))); self.M.append(mi)
    def objeto(self, nome, mats, colecao, loc=(0, 0, 0), pai=None):
        if not self.F: return None
        me = bpy.data.meshes.new(nome)
        me.from_pydata(self.V, [], self.F)
        for m in mats: me.materials.append(m)
        me.polygons.foreach_set("material_index", self.M)
        me.validate(); me.update()
        ob = bpy.data.objects.new(nome, me)
        colecao.objects.link(ob)
        if pai is not None:
            ob.parent = pai; ob.location = loc      # coordenadas locais relativas ao Empty (sem parent inverse)
        else:
            ob.location = loc
        return ob

def empty(nome, loc, colecao):
    e = bpy.data.objects.new(nome, None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 2
    e.location = loc; colecao.objects.link(e); return e

# ---------------------------------------------------------------- assets da referência (02_correcoes_0310.blend, coleção Biblioteca_ref)
ROT = {"S": 0.0, "N": math.pi, "O": -math.pi / 2, "L": math.pi / 2}   # frente do modelo (-Y) -> para fora da parede
def ref_mesh(n): return bpy.data.meshes.get(n)
def instancia(nome, malha, colecao, loc, rz=0.0, esc=1.0, pai=None):
    ob = bpy.data.objects.new(nome, malha); colecao.objects.link(ob)
    if pai is not None: ob.parent = pai
    ob.location = loc; ob.rotation_euler = (0, 0, rz); ob.scale = (esc, esc, esc); return ob
def ponto_lado(lado, u, X0, X1, Y0, Y1, fora):
    """Ponto na face 'lado' (coordenadas locais do prédio), u ao longo da parede, 'fora' metros para fora."""
    if lado == "S": return (u, Y0 - fora)
    if lado == "N": return (u, Y1 + fora)
    if lado == "O": return (X0 - fora, u)
    return (X1 + fora, u)
def caixa_glb(colecao, pai, H, ocupados, X0, X1, Y0, Y1):
    """Caixa d'água da referência: diâmetro 0,9 + 0,1·H (1,0–2,2 m), dentro da laje, sem encostar na casa de máquinas."""
    me = ref_mesh("CaixaGLB")
    if me is None: return None
    D = min(2.2, max(1.0, 0.9 + 0.1 * H)); esc = D / 2.19; r = D / 2 + 0.25
    if X1 - X0 < 2 * r + 1.2 or Y1 - Y0 < 2 * r + 1.2: return None
    for _ in range(60):
        cx = random.uniform(X0 + 0.5 + r, X1 - 0.5 - r); cy = random.uniform(Y0 + 0.5 + r, Y1 - 0.5 - r)
        if all(not (a - r < cx < b + r and c - r < cy < d + r) for a, b, c, d in ocupados):
            return instancia("CaixaDagua", me, colecao, (cx, cy, H), random.uniform(0, 6.28), esc, pai)
    return None

# Escada de agarrar = malha da referência EscadaMao_4089 recortada (degrau a cada 0,25 m contado da laje, 0,18 m da
# parede, meia-largura 0,22, montantes rentes à laje; vão de 0,62 m na mureta) — as medidas das animações aprovadas.
ESC_MAO = {}
def malha_escada_mao(H):
    k = round(H, 2)
    if k in ESC_MAO: return ESC_MAO[k]
    src = bpy.data.meshes.get("EscadaMao_ref")
    if src is None: return None
    TOP, PX, PAREDE = 17.58, -11.3851786, -52.391     # topo, centro e plano da parede da 4089 (parede em +Y, escada para -Y)
    V = [(v.co.x - PX, v.co.y - PAREDE, v.co.z - TOP + H) for v in src.vertices]
    F = []; mi = []
    for pg in src.polygons:
        if max(V[i][2] for i in pg.vertices) < 0.05: continue      # degraus/suportes abaixo do chão saem
        F.append(tuple(pg.vertices)); mi.append(pg.material_index)
    V = [(x, y, 0.0 if z < 0.0 else z) for x, y, z in V]           # pé dos montantes no chão
    me = bpy.data.meshes.new(f"EscadaMao_H{k:.2f}"); me.from_pydata(V, [], F)
    for m_ in src.materials: me.materials.append(m_)
    me.polygons.foreach_set("material_index", mi); me.validate(); me.update()
    me.use_fake_user = False
    ESC_MAO[k] = me; return me

# ---------------------------------------------------------------- materiais
M = {}
def mats():
    M["asfalto"] = mat("Asfalto", hexc("#4a4c4f"), 0.95)
    M["terreno"] = mat("Terreno", hexc("#6d7f5a"), 0.95)
    M["calcada"] = mat("Calcada_mosaico", hexc("#d8c3b0"), 0.9)
    M["meio_fio"] = mat("Meio_fio", hexc("#bdb7ad"), 0.9)
    M["grama"] = mat("Grama_canteiro", hexc("#5da83c"), 0.95)
    M["branco"] = mat("Faixa_branca", hexc("#f2f2ee"), 0.6)
    M["amarelo"] = mat("Faixa_amarela", hexc("#e8c23a"), 0.6)
    M["vidro"] = mat("Vidro_janela", hexc("#2d4f7c"), 0.2, 0.0)
    M["vidro_escuro"] = mat("Vidro_torre_escura", hexc("#17263f"), 0.15, 0.1)
    M["vidro_claro"] = mat("Vidro_vitrine", hexc("#8fb7d6"), 0.15)
    M["esquadria"] = mat("Esquadria", hexc("#f4f1ea"), 0.6)
    M["esquadria_escura"] = mat("Esquadria_escura", hexc("#3a3d42"), 0.6)
    M["telha"] = mat("Telha_laranja", hexc("#d8602a"), 0.9)
    M["laje"] = mat("Laje_cobertura", hexc("#b9b3a6"), 0.95)
    M["concreto"] = mat("Concreto_claro", hexc("#d9d4c7"), 0.9)
    M["porta"] = mat("Porta_madeira", hexc("#7a4b2a"), 0.8)
    M["tronco"] = mat("Tronco_palmeira", hexc("#8d6c4b"), 0.9)
    M["folha"] = mat("Folha_palmeira", hexc("#3f9c3c"), 0.8)
    M["copa"] = mat("Copa_arvore", hexc("#4aa33a"), 0.85)
    M["caixa"] = mat("Caixa_dagua", hexc("#3f6fb3"), 0.7)
    M["metal"] = mat("Metal_grade", hexc("#4d5157"), 0.5, 0.6)
    M["cupula"] = mat("Cupula_laranja", hexc("#e07a2b"), 0.6)
    M["verde_torre"] = mat("Faixa_verde_torre", hexc("#2e7d5b"), 0.7)
    for i, h in enumerate(["#ece0c4", "#f3e9d2", "#f2f0e8", "#e9c75c", "#f1cf6e", "#e9a463", "#c5d8e6", "#d2cbbf", "#f0d9b5", "#e6b8a2"]):
        M[f"parede{i}"] = mat(f"Parede_{i}", hexc(h), 0.9)
    for i, h in enumerate(["#d9402e", "#2d7fc1", "#2f9e5a", "#e2a324", "#8a4fb0", "#ffffff"]):
        M[f"toldo{i}"] = mat(f"Toldo_{i}", hexc(h), 0.8)
    M["cinza_torre"] = mat("Parede_torre_cinza", hexc("#b7b3aa"), 0.85)
    M["bege_torre"] = mat("Parede_torre_bege", hexc("#e4d6b8"), 0.85)

# ---------------------------------------------------------------- raster de ocupação (0,5 m)
RES = 0.5
NX = int((LIM["x1"] - LIM["x0"]) / RES) + 1; NY = int((LIM["y1"] - LIM["y0"]) / RES) + 1
def ix(x): return min(max(int((x - LIM["x0"]) / RES), 0), NX - 1)
def iy(y): return min(max(int((y - LIM["y0"]) / RES), 0), NY - 1)
rua_mask = np.zeros((NY, NX), bool)      # asfalto (ruas + pistas)
livre = np.zeros((NY, NX), bool)         # onde pode nascer prédio (quadra menos calçada)
ocup = np.zeros((NY, NX), bool)          # ocupado por prédio
def marca(a, x0, x1, y0, y1, val=True):
    a[iy(y0):iy(y1) + 1, ix(x0):ix(x1) + 1] = val
def cheio(a, x0, x1, y0, y1):
    return bool(a[iy(y0):iy(y1) + 1, ix(x0):ix(x1) + 1].all())
def vazio(a, x0, x1, y0, y1):
    return not bool(a[iy(y0):iy(y1) + 1, ix(x0):ix(x1) + 1].any())

RUAS = P["ruas"]; CANT = P["canteiros"]; TORRES = P["torres"]
for r in RUAS: marca(rua_mask, r["x0"], r["x1"], r["y0"], r["y1"])
for c in CANT: marca(rua_mask, c["x0"], c["x1"], c["y0"], c["y1"])
livre[:] = True
for r in RUAS: marca(livre, r["x0"] - CALCADA, r["x1"] + CALCADA, r["y0"] - CALCADA, r["y1"] + CALCADA, False)
for c in CANT: marca(livre, c["x0"], c["x1"], c["y0"] - CALCADA, c["y1"] + CALCADA, False)
# fora dos limites: nada
livre[:, :ix(LIM["x0"] + 0.5)] = False; livre[:, ix(LIM["x1"] - 0.5):] = False
livre[:iy(LIM["y0"] + 0.5), :] = False; livre[iy(LIM["y1"] - 0.5):, :] = False

# ---------------------------------------------------------------- chão e ruas
def etapa_chao():
    c = col("Chao", col("Centro"))
    m = Malha(); m.quad_z(LIM["x0"] - 40, LIM["x1"] + 40, LIM["y0"] - 40, LIM["y1"] + 40, -0.05, 0)
    m.objeto("Terreno_base", [M["terreno"]], c)
    # asfalto contínuo embaixo de tudo (evita frestas); ruas separadas por cima só como objetos de sinalização
    m = Malha(); m.quad_z(LIM["x0"], LIM["x1"], LIM["y0"], LIM["y1"], 0.0, 0)
    m.objeto("Asfalto_base", [M["asfalto"]], c)

def segmentos_h(r):
    """Divide uma rua horizontal pelos trechos sem rua vertical por cima (cruzamentos ficam com a vertical)."""
    cortes = []
    for v in RUAS:
        if v["eixo"] == "v" and v["x0"] < r["x1"] and v["x1"] > r["x0"] and v["y0"] < r["y1"] and v["y1"] > r["y0"]:
            cortes.append((v["x0"], v["x1"]))
    cortes.sort(); x = r["x0"]; segs = []
    for a, b in cortes:
        if a > x + 0.3: segs.append((x, min(a, r["x1"])))
        x = max(x, b)
    if x < r["x1"] - 0.3: segs.append((x, r["x1"]))
    return segs

def etapa_ruas():
    c = col("Ruas", col("Centro"))
    for r in RUAS:
        if r["eixo"] == "v":
            m = Malha(); m.quad_z(r["x0"], r["x1"], r["y0"], r["y1"], 0.004, 0)
            m.objeto("Rua_" + r["nome"], [M["asfalto"]], c)
        else:
            for i, (a, b) in enumerate(segmentos_h(r)):
                m = Malha(); m.quad_z(a, b, r["y0"], r["y1"], 0.004, 0)
                m.objeto(f"Rua_{r['nome']}_{i + 1}", [M["asfalto"]], c)

def tracejado(m, eixo, c, a, b, larg, dash, gap, mi, z):
    t = a + 1.0
    while t + dash < b - 1.0:
        if eixo == "v": m.quad_z(c - larg / 2, c + larg / 2, t, t + dash, z, mi)
        else: m.quad_z(t, t + dash, c - larg / 2, c + larg / 2, z, mi)
        t += dash + gap

def etapa_sinalizacao():
    c = col("Sinalizacao", col("Centro")); z = 0.012
    for r in RUAS:
        m = Malha(); mats_ = [M["branco"], M["amarelo"]]
        w = (r["x1"] - r["x0"]) if r["eixo"] == "v" else (r["y1"] - r["y0"])
        cen = (r["x0"] + r["x1"]) / 2 if r["eixo"] == "v" else (r["y0"] + r["y1"]) / 2
        segs = [(r["y0"], r["y1"])] if r["eixo"] == "v" else segmentos_h(r)
        for a, b in segs:
            if r["tipo"] == "avenida":
                for d in (-0.18, 0.18):
                    if r["eixo"] == "v": m.quad_z(cen + d - 0.07, cen + d + 0.07, a + 1, b - 1, z, 1)
                for d in (-w / 4, w / 4):
                    tracejado(m, r["eixo"], cen + d, a, b, 0.14, 3, 6, 0, z)
            elif r["tipo"] == "pista":
                tracejado(m, r["eixo"], cen, a, b, 0.14, 3, 6, 1, z)
                if w > 7:
                    for d in (-w / 4, w / 4): tracejado(m, r["eixo"], cen + d, a, b, 0.12, 2, 8, 0, z)
            else:
                tracejado(m, r["eixo"], cen, a, b, 0.12, 2, 4, 0, z)
        m.objeto("Faixas_" + r["nome"], mats_, c)
    # faixas de pedestre em cada cruzamento (nos 4 braços)
    m = Malha(); n = 0
    vs = [r for r in RUAS if r["eixo"] == "v"]; hs = [r for r in RUAS if r["eixo"] == "h"]
    for v in vs:
        for h in hs:
            if not (v["x0"] < h["x1"] and v["x1"] > h["x0"] and v["y0"] < h["y1"] and v["y1"] > h["y0"]): continue
            ox0, ox1, oy0, oy1 = max(v["x0"], h["x0"]), min(v["x1"], h["x1"]), max(v["y0"], h["y0"]), min(v["y1"], h["y1"])
            bracos = []
            if h["x0"] < ox0 - 3: bracos.append(("h", ox0 - 4.0, ox0 - 1.0, oy0, oy1))
            if h["x1"] > ox1 + 3: bracos.append(("h", ox1 + 1.0, ox1 + 4.0, oy0, oy1))
            if v["y0"] < oy0 - 3: bracos.append(("v", oy0 - 4.0, oy0 - 1.0, ox0, ox1))
            if v["y1"] > oy1 + 3: bracos.append(("v", oy1 + 1.0, oy1 + 4.0, ox0, ox1))
            for e, a, b, p0, p1 in bracos:
                t = p0 + 0.6
                while t + 0.5 <= p1 - 0.4:
                    if e == "h": m.quad_z(a, b, t, t + 0.5, z, 0)
                    else: m.quad_z(t, t + 0.5, a, b, z, 0)
                    t += 1.0
                n += 1
    m.objeto("Faixas_pedestre", [M["branco"]], c)
    print("faixas de pedestre:", n)

# ---------------------------------------------------------------- calçadas e canteiros
def etapa_calcadas():
    """Uma laje por quadra (componente conexa do que não é rua), com meio-fio."""
    c = col("Calcadas", col("Centro"))
    quadra = ~rua_mask
    quadra[:, :ix(LIM["x0"] + 0.3)] = False; quadra[:, ix(LIM["x1"] - 0.3):] = False
    quadra[:iy(LIM["y0"] + 0.3), :] = False; quadra[iy(LIM["y1"] - 0.3):, :] = False
    lab = np.zeros_like(quadra, dtype=np.int32); nq = 0
    # rotulagem por varredura (flood fill iterativo)
    for j0 in range(NY):
        for i0 in range(NX):
            if quadra[j0, i0] and lab[j0, i0] == 0:
                nq += 1; pilha = [(j0, i0)]; lab[j0, i0] = nq
                while pilha:
                    j, i = pilha.pop()
                    for dj, di in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        jj, ii = j + dj, i + di
                        if 0 <= jj < NY and 0 <= ii < NX and quadra[jj, ii] and lab[jj, ii] == 0:
                            lab[jj, ii] = nq; pilha.append((jj, ii))
    global QUADRAS
    QUADRAS = []
    for q in range(1, nq + 1):
        js, is_ = np.nonzero(lab == q)
        if len(js) < 40: continue
        x0, x1 = LIM["x0"] + is_.min() * RES, LIM["x0"] + (is_.max() + 1) * RES
        y0, y1 = LIM["y0"] + js.min() * RES, LIM["y0"] + (js.max() + 1) * RES
        QUADRAS.append(dict(id=len(QUADRAS) + 1, lab=q, x0=x0, x1=x1, y0=y0, y1=y1))
        # laje: linhas da quadra (retângulos por linha do raster agrupados) -> retângulo se for cheio, senão por faixas
        m = Malha(); mats_ = [M["calcada"], M["meio_fio"]]
        sub = (lab == q)
        if sub[iy(y0):iy(y1), ix(x0):ix(x1)].all():
            m.box(x0, x1, y0, y1, 0, ALT_CALCADA, 1); m.quad_z(x0, x1, y0, y1, ALT_CALCADA + 0.001, 0)
        else:
            # faixas horizontais de células contíguas
            for j in range(iy(y0), iy(y1) + 1):
                linha = sub[j]; i = ix(x0)
                while i <= ix(x1):
                    if linha[i]:
                        k = i
                        while k + 1 < NX and linha[k + 1]: k += 1
                        fx0, fx1 = LIM["x0"] + i * RES, LIM["x0"] + (k + 1) * RES
                        fy0, fy1 = LIM["y0"] + j * RES, LIM["y0"] + (j + 1) * RES
                        m.box(fx0, fx1, fy0, fy1, 0, ALT_CALCADA, 1, topo=False); m.quad_z(fx0, fx1, fy0, fy1, ALT_CALCADA, 0)
                        i = k + 1
                    else: i += 1
        m.objeto(f"Calcada_quadra_{len(QUADRAS)}", mats_, c)
    print("quadras:", len(QUADRAS))
    json.dump(QUADRAS, open(os.path.join(PASTA, "quadras_centro.json"), "w"), indent=1)

def etapa_canteiros():
    c = col("Canteiros", col("Centro"))
    for k in CANT:
        # canteiro cortado pela avenida central e pelos anéis
        segs = segmentos_h(dict(x0=k["x0"], x1=k["x1"], y0=k["y0"], y1=k["y1"]))
        for i, (a, b) in enumerate(segs):
            m = Malha(); m.box(a, b, k["y0"], k["y1"], 0, ALT_CALCADA, 1); m.quad_z(a + 0.4, b - 0.4, k["y0"] + 0.4, k["y1"] - 0.4, ALT_CALCADA + 0.002, 0)
            m.objeto(f"{k['nome']}_{i + 1}", [M["grama"], M["meio_fio"]], c)

# ---------------------------------------------------------------- árvores
PALMAS = []
def malha_palmeira(nome, h, n_folhas=11, semente=0):
    rnd = random.Random(semente); m = Malha()
    lean = (rnd.uniform(-0.6, 0.6), rnd.uniform(-0.6, 0.6))
    m.cil(0, 0, 0, h, 0.28, 0.2, 8, 0, topo=True, lean=lean)
    cx, cy = lean
    for i in range(n_folhas):
        a = 2 * math.pi * i / n_folhas + rnd.uniform(-0.2, 0.2)
        L = rnd.uniform(2.6, 3.4); w0 = 0.55
        pts = []
        for s in range(5):
            t = s / 4; r = L * t; z = h + 0.3 + 1.2 * t - 2.0 * t * t
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a), z, w0 * (1 - 0.85 * t)))
        for s in range(4):
            x0, y0, z0, w_0 = pts[s]; x1, y1, z1, w_1 = pts[s + 1]
            nx, ny = -math.sin(a), math.cos(a)
            m.quad((x0 - nx * w_0, y0 - ny * w_0, z0), (x0 + nx * w_0, y0 + ny * w_0, z0),
                   (x1 + nx * w_1, y1 + ny * w_1, z1), (x1 - nx * w_1, y1 - ny * w_1, z1), 1)
    me = bpy.data.meshes.new(nome); me.from_pydata(m.V, [], m.F)
    me.materials.append(M["tronco"]); me.materials.append(M["folha"])
    me.polygons.foreach_set("material_index", m.M); me.validate(); me.update()
    return me

def malha_arvore(nome, h, semente=0):
    rnd = random.Random(semente); m = Malha()
    m.cil(0, 0, 0, h * 0.45, 0.22, 0.16, 7, 0)
    # copa = icosfera achatada (aproximada por 2 anéis + polos)
    r = h * 0.42; zc = h * 0.62
    aneis = [(0.0, -1.0), (0.55, -0.72), (0.86, -0.3), (1.0, 0.15), (0.85, 0.6), (0.5, 0.9)]
    aneis = [(rr * r, zc + zz * r * 0.9) for rr, zz in aneis]
    n = 8
    prev = None
    for k, (rr, zz) in enumerate(aneis):
        ring = [(rr * math.cos(2 * math.pi * i / n + k * 0.2), rr * math.sin(2 * math.pi * i / n + k * 0.2), zz) for i in range(n)]
        if prev is not None:
            for i in range(n):
                j = (i + 1) % n; m.quad(prev[i], prev[j], ring[j], ring[i], 1)
        prev = ring
    topo = (0, 0, zc + r * 0.95)
    for i in range(n):
        j = (i + 1) % n; m.tri(prev[i], prev[j], topo, 1)
    me = bpy.data.meshes.new(nome); me.from_pydata(m.V, [], m.F)
    me.materials.append(M["tronco"]); me.materials.append(M["copa"])
    me.polygons.foreach_set("material_index", m.M); me.validate(); me.update()
    return me

ARV_N = [0]
def planta_arvore(tipo, x, y, c):
    global PALMAS
    if not PALMAS:
        PALMAS = [malha_palmeira(f"Palmeira_tipo{i}", h, semente=i) for i, h in enumerate((6.5, 7.5, 8.5, 5.5))]
        PALMAS += [malha_arvore(f"Arvore_tipo{i}", h, semente=i) for i, h in enumerate((5.0, 6.0, 4.5))]
    refs = [bpy.data.meshes.get(n) for n in ("palmeira", "palmeira.001", "palmeira.002", "palmeira.003")]
    refs = []   # palmeira da referência é billboard (placas cruzadas com foto): não combina com o visual cartunesco
    if tipo == "palmeira" and refs:
        me = random.choice(refs); ARV_N[0] += 1
        zmin = min(v.co.z for v in me.vertices); s = random.uniform(0.85, 1.1)
        ob = bpy.data.objects.new(f"Palmeira_{ARV_N[0]:03d}", me)
        ob.location = (x, y, ALT_CALCADA - zmin * s); ob.rotation_euler = (0, 0, random.uniform(0, 6.28)); ob.scale = (s, s, s)
        c.objects.link(ob); marca(ocup, x - 0.4, x + 0.4, y - 0.4, y + 0.4); return ob
    me = random.choice(PALMAS[:4]) if tipo == "palmeira" else random.choice(PALMAS[4:])
    ARV_N[0] += 1
    ob = bpy.data.objects.new(f"{'Palmeira' if tipo == 'palmeira' else 'Arvore'}_{ARV_N[0]:03d}", me)
    ob.location = (x, y, ALT_CALCADA); ob.rotation_euler = (0, 0, random.uniform(0, 6.28))
    s = random.uniform(0.9, 1.15); ob.scale = (s, s, s)
    c.objects.link(ob); return ob

def etapa_arvores():
    c = col("Arvores", col("Centro"))
    # palmeiras nos canteiros do bulevar
    for k in CANT:
        for a, b in segmentos_h(dict(x0=k["x0"], x1=k["x1"], y0=k["y0"], y1=k["y1"])):
            x = a + 4.0
            while x < b - 3.0:
                planta_arvore("palmeira", x, (k["y0"] + k["y1"]) / 2 + random.uniform(-0.6, 0.6), c); x += 7.0
    # palmeiras na calçada ao longo das ruas (1,2 m do meio-fio), onde a calçada é livre
    n = 0
    for r in RUAS:
        passo = 9.0 if r["tipo"] in ("avenida", "pista") else 14.0
        if r["eixo"] == "v":
            for lado, x in ((-1, r["x0"] - 1.2), (1, r["x1"] + 1.2)):
                y = r["y0"] + 6
                while y < r["y1"] - 6:
                    if vazio(rua_mask, x - 0.8, x + 0.8, y - 0.8, y + 0.8) and vazio(ocup, x - 1.5, x + 1.5, y - 1.5, y + 1.5):
                        planta_arvore("palmeira" if random.random() < 0.7 else "arvore", x, y, c); n += 1
                    y += passo + random.uniform(-2, 2)
        else:
            for lado, y in ((-1, r["y0"] - 1.2), (1, r["y1"] + 1.2)):
                x = r["x0"] + 6
                while x < r["x1"] - 6:
                    if vazio(rua_mask, x - 0.8, x + 0.8, y - 0.8, y + 0.8) and vazio(ocup, x - 1.5, x + 1.5, y - 1.5, y + 1.5):
                        planta_arvore("palmeira" if random.random() < 0.7 else "arvore", x, y, c); n += 1
                    x += passo + random.uniform(-2, 2)
    # árvores nos miolos das quadras (células livres não ocupadas, a 2 m dos prédios)
    k = 0
    for q in globals().get("QUADRAS", []):
        for _ in range(60):
            x = random.uniform(q["x0"] + 2, q["x1"] - 2); y = random.uniform(q["y0"] + 2, q["y1"] - 2)
            if cheio(livre, x - 1, x + 1, y - 1, y + 1) and vazio(ocup, x - 2.2, x + 2.2, y - 2.2, y + 2.2) and vazio(ARV_MASK, x - 3, x + 3, y - 3, y + 3):
                planta_arvore("palmeira" if random.random() < 0.6 else "arvore", x, y, c)
                marca(ARV_MASK, x - 1, x + 1, y - 1, y + 1); k += 1
    print("árvores: canteiro/rua", n, "miolo", k, "total", ARV_N[0])
ARV_MASK = np.zeros((NY, NX), bool)

# ---------------------------------------------------------------- prédios
PRED_N = [0]
def lados_rua(x0, x1, y0, y1):
    """Quais lados do lote dão para a rua (calçada): testa 1 m além da calçada."""
    d = CALCADA + 1.0; lados = set()
    if not vazio(rua_mask, x0, x1, y0 - d, y0 - CALCADA + 0.2): lados.add("S")
    if not vazio(rua_mask, x0, x1, y1 + CALCADA - 0.2, y1 + d): lados.add("N")
    if not vazio(rua_mask, x0 - d, x0 - CALCADA + 0.2, y0, y1): lados.add("O")
    if not vazio(rua_mask, x1 + CALCADA - 0.2, x1 + d, y0, y1): lados.add("L")
    return lados

def janela(m, lado, u, z, w, h, X0, X1, Y0, Y1, mi_esq, mi_vid, peit=True):
    """Janela na parede 'lado', centrada na coordenada u ao longo da parede, base z, largura w, altura h."""
    e = 0.08; f = 0.1   # saliência da esquadria / espessura da moldura
    if lado in ("S", "N"):
        y = Y0 if lado == "S" else Y1; s = -1 if lado == "S" else 1
        ya, yb = (y + s * e, y) if s < 0 else (y, y + s * e)
        # moldura (4 barras)
        m.box(u - w / 2, u + w / 2, ya, yb, z, z + f, mi_esq); m.box(u - w / 2, u + w / 2, ya, yb, z + h - f, z + h, mi_esq)
        m.box(u - w / 2, u - w / 2 + f, ya, yb, z + f, z + h - f, mi_esq); m.box(u + w / 2 - f, u + w / 2, ya, yb, z + f, z + h - f, mi_esq)
        m.box(u - w / 2, u + w / 2, ya, yb, z + h / 2 - 0.03, z + h / 2 + 0.03, mi_esq)
        yv = y + s * 0.01
        if s < 0: m.quad((u - w / 2, yv, z), (u + w / 2, yv, z), (u + w / 2, yv, z + h), (u - w / 2, yv, z + h), mi_vid)
        else: m.quad((u + w / 2, yv, z), (u - w / 2, yv, z), (u - w / 2, yv, z + h), (u + w / 2, yv, z + h), mi_vid)
        if peit:
            ya2, yb2 = (y - 0.14, y) if s < 0 else (y, y + 0.14)
            m.box(u - w / 2 - 0.08, u + w / 2 + 0.08, ya2, yb2, z - 0.06, z, mi_esq)
    else:
        x = X0 if lado == "O" else X1; s = -1 if lado == "O" else 1
        xa, xb = (x + s * e, x) if s < 0 else (x, x + s * e)
        m.box(xa, xb, u - w / 2, u + w / 2, z, z + f, mi_esq); m.box(xa, xb, u - w / 2, u + w / 2, z + h - f, z + h, mi_esq)
        m.box(xa, xb, u - w / 2, u - w / 2 + f, z + f, z + h - f, mi_esq); m.box(xa, xb, u + w / 2 - f, u + w / 2, z + f, z + h - f, mi_esq)
        m.box(xa, xb, u - w / 2, u + w / 2, z + h / 2 - 0.03, z + h / 2 + 0.03, mi_esq)
        xv = x + s * 0.01
        if s < 0: m.quad((xv, u + w / 2, z), (xv, u - w / 2, z), (xv, u - w / 2, z + h), (xv, u + w / 2, z + h), mi_vid)
        else: m.quad((xv, u - w / 2, z), (xv, u + w / 2, z), (xv, u + w / 2, z + h), (xv, u - w / 2, z + h), mi_vid)
        if peit:
            xa2, xb2 = (x - 0.14, x) if s < 0 else (x, x + 0.14)
            m.box(xa2, xb2, u - w / 2 - 0.08, u + w / 2 + 0.08, z - 0.06, z, mi_esq)

def predio_comum(q, x0, x1, y0, y1, andares, lados, cor, colecao):
    """Prédio comum (2–10 andares): corpo, janelas, térreo comercial nos lados de rua, sacadas, cobertura."""
    PRED_N[0] += 1; nome = f"Predio_Q{q}_{PRED_N[0]:03d}"
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    X0, X1, Y0, Y1 = x0 - cx, x1 - cx, y0 - cy, y1 - cy
    base = ALT_CALCADA
    e = empty(nome, (cx, cy, base), colecao)
    H = H_TERREO + H_PISO * (andares - 1)
    telha = andares <= 4 and random.random() < 0.45
    pm = M[cor]
    # corpo
    # escada de agarrar até o terraço (prédios de 2 andares com laje): de preferência lado sem rua, 2 m livres na frente
    esc = None
    if not telha and andares == 2 and H <= 8.5 and random.random() < 0.5 and ref_mesh("EscadaMao_ref") is not None:
        for lado in sorted("SNOL", key=lambda l: (l in lados, random.random())):
            Lw = (X1 - X0) if lado in "SN" else (Y1 - Y0)
            if Lw < 4: continue
            u = (X0 if lado in "SN" else Y0) + Lw * random.choice((0.2, 0.8))
            ax, ay = ponto_lado(lado, u, X0, X1, Y0, Y1, 0.0); bx, by = ponto_lado(lado, u, X0, X1, Y0, Y1, 2.0)
            zx0, zx1 = cx + min(ax, bx), cx + max(ax, bx); zy0, zy1 = cy + min(ay, by), cy + max(ay, by)
            if lado in "SN": zx0, zx1 = cx + u - 0.7, cx + u + 0.7
            else: zy0, zy1 = cy + u - 0.7, cy + u + 0.7
            if lado == "S": zy1 -= 0.3
            if lado == "N": zy0 += 0.3
            if lado == "O": zx1 -= 0.3
            if lado == "L": zx0 += 0.3
            if vazio(rua_mask, zx0, zx1, zy0, zy1) and vazio(ocup, zx0, zx1, zy0, zy1):
                esc = (lado, u); marca(ocup, zx0, zx1, zy0, zy1); break
    m = Malha()
    m.box(X0, X1, Y0, Y1, 0, H, 0, topo=telha)
    if not telha:
        m.quad_z(X0, X1, Y0, Y1, H + 0.001, 1)        # laje da cobertura
        t_ = 0.2; hp_ = H_PLATIBANDA
        for lado in "SNOL":
            if lado in "SN":
                ya, yb = (Y0, Y0 + t_) if lado == "S" else (Y1 - t_, Y1); pecas = [(X0, X1)]
            else:
                xa, xb = (X0, X0 + t_) if lado == "O" else (X1 - t_, X1); pecas = [(Y0 + t_, Y1 - t_)]
            if esc and esc[0] == lado:
                a, b = pecas[0]; pecas = [(a, esc[1] - 0.31), (esc[1] + 0.31, b)]   # vão de 0,62 m
            for a, b in pecas:
                if b - a < 0.05: continue
                if lado in "SN": m.box(a, b, ya, yb, H, H + hp_, 0)
                else: m.box(xa, xb, a, b, H, H + hp_, 0)
    m.objeto("Corpo", [pm, M["laje"]], colecao, pai=e)
    if esc:
        me_e = malha_escada_mao(H)
        if me_e:
            ex, ey = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, 0.0)
            ob = instancia("EscadaMao", me_e, colecao, (ex, ey, 0.0), ROT[esc[0]], 1.0, e)
            ob["escada_mao"] = json.dumps(dict(lado=esc[0], topo=H + ALT_CALCADA, chao=ALT_CALCADA, passo=0.25, afasta=0.18, meia_largura=0.22, vao_mureta=0.62))
    # cinta de laje entre térreo e 1º andar (marquise fina) nos lados de rua
    # janelas
    mj = Malha(); comercio = Malha(); told = Malha(); sac = Malha()
    tem_sacada = andares >= 4 and random.random() < 0.45
    mi_esq = 0 if random.random() < 0.7 else 2
    for lado in "SNOL":
        L = (X1 - X0) if lado in "SN" else (Y1 - Y0)
        u0 = X0 if lado in "SN" else Y0
        n = max(1, int((L - 1.2) / 2.3)); passo = L / n
        rua = lado in lados
        for a in range(andares):
            z = (H_TERREO if a >= 1 else 0) + H_PISO * (a - 1) if a >= 1 else 0
            if a == 0:
                if rua:
                    # térreo comercial: vitrines + porta + toldo
                    nv = max(1, int(L / 4.5)); pv = L / nv
                    um = u0 + L / 2
                    for k in range(nv):
                        u = u0 + pv * (k + 0.5); w = pv - 0.8
                        if abs(u - um) < (w / 2 + 0.9):           # vitrine que cruza a porta: vira duas meias vitrines
                            for uu, ww in ((um - 0.9 - (um - 0.9 - (u - w / 2)) / 2, um - 0.9 - (u - w / 2)), (um + 0.9 + ((u + w / 2) - um - 0.9) / 2, (u + w / 2) - um - 0.9)):
                                if ww > 0.8: janela(comercio, lado, uu, 0.5, ww, 3.0, X0, X1, Y0, Y1, 2, 1, peit=False)
                            continue
                        janela(comercio, lado, u, 0.5, w, 3.0, X0, X1, Y0, Y1, 2, 1, peit=False)
                        if random.random() < 0.6:
                            # toldo: lona inclinada saindo 1,1 m, sobre a vitrine
                            zt0, zt1 = 3.55, 3.95; sai = 1.1; mi = 0
                            if lado == "S": told.quad((u - w / 2, Y0 - sai, zt0), (u + w / 2, Y0 - sai, zt0), (u + w / 2, Y0, zt1), (u - w / 2, Y0, zt1), mi)
                            elif lado == "N": told.quad((u + w / 2, Y1 + sai, zt0), (u - w / 2, Y1 + sai, zt0), (u - w / 2, Y1, zt1), (u + w / 2, Y1, zt1), mi)
                            elif lado == "O": told.quad((X0 - sai, u + w / 2, zt0), (X0 - sai, u - w / 2, zt0), (X0, u - w / 2, zt1), (X0, u + w / 2, zt1), mi)
                            else: told.quad((X1 + sai, u - w / 2, zt0), (X1 + sai, u + w / 2, zt0), (X1, u + w / 2, zt1), (X1, u - w / 2, zt1), mi)
                    # porta no meio
                    nome_p = "AbGLB_porta_predio" if andares >= 4 else "AbGLB_porta_loja"
                    if ref_mesh(nome_p):
                        px_, py_ = ponto_lado(lado, um, X0, X1, Y0, Y1, 0.06)
                        instancia("Porta", ref_mesh(nome_p), colecao, (px_, py_, 0.0), ROT[lado], 1.0, e)
                        for sgn in (-1, 1):   # vasos no chão dos dois lados da porta
                            pl = ref_mesh(random.choice(["PlantaGLB_dypsis", "PlantaGLB_strelitzia_lite", "PlantaGLB_yucca_lite"]))
                            if pl and random.random() < 0.5:
                                vx, vy = ponto_lado(lado, um + sgn * 1.3, X0, X1, Y0, Y1, 0.55)
                                instancia("Vaso", pl, colecao, (vx, vy, 0.0), random.uniform(0, 6.28), 0.9, e)
                    else:
                        janela(comercio, lado, um, 0.0, 1.2, 2.4, X0, X1, Y0, Y1, 2, 3, peit=False)
                else:
                    for k in range(n):
                        if esc and esc[0] == lado and abs(u0 + passo * (k + 0.5) - esc[1]) < 1.1: continue
                        janela(mj, lado, u0 + passo * (k + 0.5), 1.3, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)
            else:
                z = H_TERREO + H_PISO * (a - 1)
                for k in range(n):
                    u = u0 + passo * (k + 0.5)
                    if tem_sacada and rua and k % 2 == 0 and passo > 2.6:
                        # sacada: porta de vidro + laje 1,2 m + grade
                        janela(mj, lado, u, z + 0.05, 1.4, 2.2, X0, X1, Y0, Y1, mi_esq, 1, peit=False)
                        ws = min(2.4, passo - 0.3); d = 1.2
                        if lado == "S": sac.box(u - ws / 2, u + ws / 2, Y0 - d, Y0, z - 0.15, z, 0); sac.box(u - ws / 2, u + ws / 2, Y0 - d, Y0 - d + 0.05, z, z + 1.05, 1); sac.box(u - ws / 2, u - ws / 2 + 0.05, Y0 - d, Y0, z, z + 1.05, 1); sac.box(u + ws / 2 - 0.05, u + ws / 2, Y0 - d, Y0, z, z + 1.05, 1)
                        elif lado == "N": sac.box(u - ws / 2, u + ws / 2, Y1, Y1 + d, z - 0.15, z, 0); sac.box(u - ws / 2, u + ws / 2, Y1 + d - 0.05, Y1 + d, z, z + 1.05, 1); sac.box(u - ws / 2, u - ws / 2 + 0.05, Y1, Y1 + d, z, z + 1.05, 1); sac.box(u + ws / 2 - 0.05, u + ws / 2, Y1, Y1 + d, z, z + 1.05, 1)
                        elif lado == "O": sac.box(X0 - d, X0, u - ws / 2, u + ws / 2, z - 0.15, z, 0); sac.box(X0 - d, X0 - d + 0.05, u - ws / 2, u + ws / 2, z, z + 1.05, 1); sac.box(X0 - d, X0, u - ws / 2, u - ws / 2 + 0.05, z, z + 1.05, 1); sac.box(X0 - d, X0, u + ws / 2 - 0.05, u + ws / 2, z, z + 1.05, 1)
                        else: sac.box(X1, X1 + d, u - ws / 2, u + ws / 2, z - 0.15, z, 0); sac.box(X1 + d - 0.05, X1 + d, u - ws / 2, u + ws / 2, z, z + 1.05, 1); sac.box(X1, X1 + d, u - ws / 2, u - ws / 2 + 0.05, z, z + 1.05, 1); sac.box(X1, X1 + d, u + ws / 2 - 0.05, u + ws / 2, z, z + 1.05, 1)
                    elif not (esc and esc[0] == lado and abs(u - esc[1]) < 1.1):
                        janela(mj, lado, u, z + 1.0, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)
    mj.objeto("Janelas", [M["esquadria"], M["vidro"], M["esquadria_escura"]], colecao, pai=e)
    comercio.objeto("Terreo_lojas", [M["esquadria"], M["vidro_claro"], M["esquadria_escura"], M["porta"]], colecao, pai=e)
    told.objeto("Toldos", [M[f"toldo{random.randrange(6)}"]], colecao, pai=e)
    sac.objeto("Sacadas", [M["concreto"], M["metal"]], colecao, pai=e)
    # cobertura
    if telha:
        mt = Malha(); b = 0.6; zr = H; L_, W_ = (X1 - X0), (Y1 - Y0)
        hr = min(L_, W_) * 0.32
        if L_ >= W_:
            r0, r1 = (X0 + W_ / 2, cy * 0 + (Y0 + Y1) / 2), (X1 - W_ / 2, (Y0 + Y1) / 2)
            A, B, C, D = (X0 - b, Y0 - b, zr), (X1 + b, Y0 - b, zr), (X1 + b, Y1 + b, zr), (X0 - b, Y1 + b, zr)
            R0, R1 = (r0[0], r0[1], zr + hr), (r1[0], r1[1], zr + hr)
            mt.quad(A, B, R1, R0, 0); mt.quad(C, D, R0, R1, 0); mt.tri(B, C, R1, 0); mt.tri(D, A, R0, 0)
        else:
            r0, r1 = ((X0 + X1) / 2, Y0 + L_ / 2), ((X0 + X1) / 2, Y1 - L_ / 2)
            A, B, C, D = (X0 - b, Y0 - b, zr), (X1 + b, Y0 - b, zr), (X1 + b, Y1 + b, zr), (X0 - b, Y1 + b, zr)
            R0, R1 = (r0[0], r0[1], zr + hr), (r1[0], r1[1], zr + hr)
            mt.quad(B, C, R1, R0, 0); mt.quad(D, A, R0, R1, 0); mt.tri(A, B, R0, 0); mt.tri(C, D, R1, 0)
        mt.quad(D, C, B, A, 1)   # forro do beiral
        mt.objeto("Telhado", [M["telha"], M["concreto"]], colecao, pai=e)
    else:
        # casa de máquinas + caixa d'água
        mk = Malha(); w = min(3.5, (X1 - X0) * 0.35); d = min(3.5, (Y1 - Y0) * 0.35)
        kx = random.uniform(X0 + 1.0, X1 - 1.0 - w); ky = random.uniform(Y0 + 1.0, Y1 - 1.0 - d)
        mk.box(kx, kx + w, ky, ky + d, H, H + 2.6, 0)
        mk.objeto("CasaMaquinas", [pm], colecao, pai=e)
        ocupados = [(kx, kx + w, ky, ky + d)]
        if esc:
            gx, gy = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, -1.0); ocupados.append((gx - 1.0, gx + 1.0, gy - 1.0, gy + 1.0))
        if caixa_glb(colecao, e, H, ocupados, X0, X1, Y0, Y1) is not None:
            marca(ocup, x0, x1, y0, y1); e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares)); return e
        mc = Malha(); r = 0.9 if andares < 7 else 1.2
        cxk = random.uniform(X0 + 1.5, X1 - 1.5); cyk = random.uniform(Y0 + 1.5, Y1 - 1.5)
        mc.cil(cxk, cyk, H, H + 0.5, 0.35, 0.35, 8, 1); mc.cil(cxk, cyk, H + 0.5, H + 0.5 + r * 1.3, r, r * 0.9, 12, 0, topo=True)
        mc.objeto("CaixaDagua", [M["caixa"], M["concreto"]], colecao, pai=e)
    marca(ocup, x0, x1, y0, y1)
    e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares))
    return e

def torre(t, q, colecao):
    PRED_N[0] += 1
    x0, x1, y0, y1 = t["x0"], t["x1"], t["y0"], t["y1"]; andares = t["andares"]; est = t["estilo"]
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; X0, X1, Y0, Y1 = x0 - cx, x1 - cx, y0 - cy, y1 - cy
    nome = f"Torre_{t['nome']}"
    e = empty(nome, (cx, cy, ALT_CALCADA), colecao)
    hp = 3.3; H = H_TERREO + hp * (andares - 1)
    lados = lados_rua(x0, x1, y0, y1)
    if est == "redonda":
        r = min(X1 - X0, Y1 - Y0) / 2
        m = Malha(); m.cil(0, 0, 0, H, r, r, 28, 0, topo=False); m.cil(0, 0, H, H + 1.0, r, r, 28, 0, topo=True)
        m.cil(0, 0, 0, H_TERREO + 0.4, r + 0.6, r + 0.6, 28, 2, topo=True)   # base comercial mais larga
        m.objeto("Corpo", [M["bege_torre"], M["vidro"], M["concreto"]], colecao, pai=e)
        mb = Malha()
        for a in range(1, andares):
            z = H_TERREO + hp * (a - 1) + 0.9
            mb.cil(0, 0, z, z + 1.6, r + 0.04, r + 0.04, 28, 0, topo=False)
            mb.cil(0, 0, z + 1.6, z + 1.9, r + 0.12, r + 0.12, 28, 1, topo=True, fundo=True)
        mb.objeto("Janelas_faixas", [M["vidro"], M["verde_torre"]], colecao, pai=e)
        mt = Malha(); r2 = r * 0.6
        mt.cil(0, 0, H + 1.0, H + 4.0, r2, r2, 20, 0, topo=False)
        mt.cil(0, 0, H + 1.5, H + 3.2, r2 + 0.05, r2 + 0.05, 20, 2, topo=False)
        # cúpula: anéis
        prev = None; n = 20
        for k in range(7):
            ang = (k / 6) * math.pi / 2; rr = r2 * math.cos(ang); zz = H + 4.0 + r2 * 0.9 * math.sin(ang)
            ring = [(rr * math.cos(2 * math.pi * i / n), rr * math.sin(2 * math.pi * i / n), zz) for i in range(n)]
            if prev is not None:
                for i in range(n):
                    j = (i + 1) % n
                    if rr > 0.01: mt.quad(prev[i], prev[j], ring[j], ring[i], 1)
                    else: mt.tri(prev[i], prev[j], (0, 0, zz), 1)
            prev = ring
        mt.objeto("Coroamento_cupula", [M["bege_torre"], M["cupula"], M["vidro"]], colecao, pai=e)
        marca(ocup, x0, x1, y0, y1)
        e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares, redonda=True))
        return e
    if est == "vidro_escuro":
        corpo, vid, esq = M["cinza_torre"], M["vidro_escuro"], M["esquadria"]
        m = Malha(); m.box(X0, X1, Y0, Y1, 0, H + 1.2, 1); m.quad_z(X0 + 0.3, X1 - 0.3, Y0 + 0.3, Y1 - 0.3, H, 0)
        m.objeto("Corpo", [M["laje"], vid], colecao, pai=e)
        mg = Malha()
        for a in range(andares + 1):
            z = (H_TERREO if a >= 1 else 0) + hp * (a - 1) if a >= 1 else 0
            mg.box(X0 - 0.05, X1 + 0.05, Y0 - 0.05, Y1 + 0.05, z - 0.02, z + 0.12, 0, fundo=True)
        for lado in "SNOL":
            L = (X1 - X0) if lado in "SN" else (Y1 - Y0); n = max(2, int(L / 2.4))
            for k in range(1, n):
                u = (X0 if lado in "SN" else Y0) + L * k / n
                if lado == "S": mg.box(u - 0.05, u + 0.05, Y0 - 0.06, Y0, 0, H, 0)
                elif lado == "N": mg.box(u - 0.05, u + 0.05, Y1, Y1 + 0.06, 0, H, 0)
                elif lado == "O": mg.box(X0 - 0.06, X0, u - 0.05, u + 0.05, 0, H, 0)
                else: mg.box(X1, X1 + 0.06, u - 0.05, u + 0.05, 0, H, 0)
        mg.objeto("Montantes", [esq], colecao, pai=e)
        mk = Malha(); mk.box(X0 + 1.5, X0 + 1.5 + min(6, (X1 - X0) * 0.4), Y0 + 1.5, Y0 + 1.5 + min(5, (Y1 - Y0) * 0.4), H, H + 3.0, 0)
        mk.objeto("CasaMaquinas", [M["laje"]], colecao, pai=e)
        marca(ocup, x0, x1, y0, y1)
        e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares))
        return e
    # bege_bandas / vidro_cinza / cinza_janelas
    pm = {"bege_bandas": M["bege_torre"], "vidro_cinza": M["cinza_torre"], "cinza_janelas": M["cinza_torre"]}[est]
    m = Malha(); m.box(X0, X1, Y0, Y1, 0, H + 1.2, 0, topo=False)
    m.quad_z(X0 + 0.3, X1 - 0.3, Y0 + 0.3, Y1 - 0.3, H, 1)
    m.box(X0 + 0.3, X1 - 0.3, Y0 + 0.3, Y1 - 0.3, H, H + 1.2, 0, topo=False)
    m.objeto("Corpo", [pm, M["laje"]], colecao, pai=e)
    mj = Malha(); com = Malha()
    for lado in "SNOL":
        L = (X1 - X0) if lado in "SN" else (Y1 - Y0); u0 = X0 if lado in "SN" else Y0
        if est == "cinza_janelas":
            n = max(1, int((L - 1.0) / 2.0)); passo = L / n
            for a in range(1, andares):
                z = H_TERREO + hp * (a - 1) + 0.9
                for k in range(n): janela(mj, lado, u0 + passo * (k + 0.5), z, 1.3, 1.6, X0, X1, Y0, Y1, 0, 1)
        else:
            # bandas contínuas de vidro por andar (recuadas 0,25 m), com pilastras a cada 6 m
            for a in range(1, andares):
                z = H_TERREO + hp * (a - 1) + 0.9; h = 1.7
                ya, yb = Y0 - 0.02, Y1 + 0.02; xa, xb = X0 - 0.02, X1 + 0.02
                if lado == "S": mj.quad((X0 + 0.5, ya, z), (X1 - 0.5, ya, z), (X1 - 0.5, ya, z + h), (X0 + 0.5, ya, z + h), 1)
                elif lado == "N": mj.quad((X1 - 0.5, yb, z), (X0 + 0.5, yb, z), (X0 + 0.5, yb, z + h), (X1 - 0.5, yb, z + h), 1)
                elif lado == "O": mj.quad((xa, Y1 - 0.5, z), (xa, Y0 + 0.5, z), (xa, Y0 + 0.5, z + h), (xa, Y1 - 0.5, z + h), 1)
                else: mj.quad((xb, Y0 + 0.5, z), (xb, Y1 - 0.5, z), (xb, Y1 - 0.5, z + h), (xb, Y0 + 0.5, z + h), 1)
            n = max(1, int(L / 6.0));
            for k in range(1, n):
                u = u0 + L * k / n
                if lado == "S": mj.box(u - 0.25, u + 0.25, Y0 - 0.3, Y0, 0, H + 1.2, 0)
                elif lado == "N": mj.box(u - 0.25, u + 0.25, Y1, Y1 + 0.3, 0, H + 1.2, 0)
                elif lado == "O": mj.box(X0 - 0.3, X0, u - 0.25, u + 0.25, 0, H + 1.2, 0)
                else: mj.box(X1, X1 + 0.3, u - 0.25, u + 0.25, 0, H + 1.2, 0)
        if lado in lados:
            nv = max(1, int(L / 5.0)); pv = L / nv
            for k in range(nv):
                janela(com, lado, u0 + pv * (k + 0.5), 0.4, pv - 1.0, 3.2, X0, X1, Y0, Y1, 2, 1, peit=False)
    mj.objeto("Janelas", [pm, M["vidro"]], colecao, pai=e)
    com.objeto("Terreo_lojas", [M["esquadria"], M["vidro_claro"], M["esquadria_escura"]], colecao, pai=e)
    # marquise do térreo
    mq = Malha(); mq.box(X0 - 1.5, X1 + 1.5, Y0 - 1.5, Y1 + 1.5, H_TERREO - 0.25, H_TERREO, 0, fundo=True)
    mq.objeto("Marquise", [M["concreto"]], colecao, pai=e)
    mk = Malha(); mk.box(X0 + 1.5, X0 + 1.5 + min(6, (X1 - X0) * 0.4), Y0 + 1.5, Y0 + 1.5 + min(5, (Y1 - Y0) * 0.4), H, H + 3.0, 0)
    mk.objeto("CasaMaquinas", [pm], colecao, pai=e)
    kx0, ky0 = X0 + 1.5, Y0 + 1.5
    if caixa_glb(colecao, e, H, [(kx0, kx0 + min(6, (X1 - X0) * 0.4), ky0, ky0 + min(5, (Y1 - Y0) * 0.4))], X0, X1, Y0, Y1) is None:
        mc = Malha(); mc.cil(X1 - 3, Y1 - 3, H, H + 2.6, 1.3, 1.2, 12, 0, topo=True)
        mc.objeto("CaixaDagua", [M["caixa"]], colecao, pai=e)
    marca(ocup, x0, x1, y0, y1)
    e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares))
    return e

def etapa_postes():
    """Postes da referência (9 m; braço para -X local) na calçada a 0,6 m do meio-fio, a cada ~30 m, braço sobre a rua."""
    c = col("Postes", col("Centro")); n = 0
    simples, caixa = ref_mesh("PosteGLB_Simples"), ref_mesh("PosteGLB_ComCaixa")
    if simples is None: print("sem PosteGLB na biblioteca"); return
    passo = 30.0
    for r in RUAS:
        if r["eixo"] == "v": lados_ = [(r["x0"] - 0.6, math.pi), (r["x1"] + 0.6, 0.0)]; a, b = r["y0"], r["y1"]
        else: lados_ = [(r["y0"] - 0.6, -math.pi / 2), (r["y1"] + 0.6, math.pi / 2)]; a, b = r["x0"], r["x1"]
        for i_l, (f, rot) in enumerate(lados_):
            t = a + (8.0 if i_l == 0 else 8.0 + passo / 2)
            while t < b - 6:
                x, y = (f, t) if r["eixo"] == "v" else (t, f)
                livre_ = vazio(rua_mask, x - 0.35, x + 0.35, y - 0.35, y + 0.35) and vazio(ocup, x - 1.0, x + 1.0, y - 1.0, y + 1.0)
                if r["eixo"] == "v": longe = vazio(rua_mask, x - 4, x - 1.0, y - 5, y + 5) if i_l == 0 else vazio(rua_mask, x + 1.0, x + 4, y - 5, y + 5)
                else: longe = vazio(rua_mask, x - 5, x + 5, y - 4, y - 1.0) if i_l == 0 else vazio(rua_mask, x - 5, x + 5, y + 1.0, y + 4)
                if livre_ and longe:
                    n += 1
                    instancia(f"Poste_{n:03d}", caixa if (caixa and n % 6 == 0) else simples, c, (x, y, ALT_CALCADA), rot)
                    marca(ocup, x - 0.4, x + 0.4, y - 0.4, y + 0.4); t += passo
                else:
                    t += 3.0
    print("postes:", n)

def quadra_de(x, y):
    for q in QUADRAS:
        if q["x0"] - 0.1 <= x <= q["x1"] + 0.1 and q["y0"] - 0.1 <= y <= q["y1"] + 0.1: return q["id"]
    return 0

def etapa_quadras():
    global QUADRAS
    if "QUADRAS" not in globals():
        QUADRAS = json.load(open(os.path.join(PASTA, "quadras_centro.json")))
    cq = col("Quadras", col("Centro"))
    cols = {q["id"]: col(f"Quadra_{q['id']}", cq) for q in QUADRAS}
    # 1) torres (marcos) nas posições da planta
    for t in TORRES:
        q = quadra_de((t["x0"] + t["x1"]) / 2, (t["y0"] + t["y1"]) / 2)
        torre(t, q, cols.get(q, cq))
    # 2) lotes ao longo das testadas de cada rua, dos dois lados
    pesos = [(2, 1), (3, 3), (4, 4), (5, 4), (6, 3), (7, 2), (8, 2), (9, 1), (10, 1)]
    def sorteia_andares():
        return random.choices([a for a, _ in pesos], [w for _, w in pesos])[0]
    cores = [k for k in M if k.startswith("parede")]
    n = 0
    frentes = []
    for r in RUAS:
        if r["eixo"] == "v":
            frentes.append(("O", r["x0"] - CALCADA, r["y0"], r["y1"]))   # lote a oeste da rua: x1 = x0rua - calçada
            frentes.append(("L", r["x1"] + CALCADA, r["y0"], r["y1"]))
        else:
            frentes.append(("S", r["y0"] - CALCADA, r["x0"], r["x1"]))
            frentes.append(("N", r["y1"] + CALCADA, r["x0"], r["x1"]))
    for k in CANT:
        frentes.append(("S", k["y0"] - CALCADA, k["x0"], k["x1"])); frentes.append(("N", k["y1"] + CALCADA, k["x0"], k["x1"]))
    random.shuffle(frentes)
    # ordem: ruas largas primeiro (avenida/bulevar), para as esquinas ficarem com elas
    for lado, f, a, b in frentes:
        t = a + random.uniform(0, 3)
        while t < b - 8:
            w = random.uniform(11, 26); d = random.uniform(12, 20)
            if t + w > b: w = b - t
            if w < 8: break
            if lado == "O": x0, x1, y0, y1 = f - d, f, t, t + w
            elif lado == "L": x0, x1, y0, y1 = f, f + d, t, t + w
            elif lado == "S": x0, x1, y0, y1 = t, t + w, f - d, f
            else: x0, x1, y0, y1 = t, t + w, f, f + d
            ok = cheio(livre, x0 + 0.6, x1 - 0.6, y0 + 0.6, y1 - 0.6) and vazio(ocup, x0 - 0.6, x1 + 0.6, y0 - 0.6, y1 + 0.6)
            if not ok:
                # tenta menos fundo
                d2 = d * 0.6
                if lado == "O": x0 = f - d2
                elif lado == "L": x1 = f + d2
                elif lado == "S": y0 = f - d2
                else: y1 = f + d2
                ok = cheio(livre, x0 + 0.6, x1 - 0.6, y0 + 0.6, y1 - 0.6) and vazio(ocup, x0 - 0.6, x1 + 0.6, y0 - 0.6, y1 + 0.6)
            if ok:
                q = quadra_de((x0 + x1) / 2, (y0 + y1) / 2)
                predio_comum(q, x0, x1, y0, y1, sorteia_andares(), lados_rua(x0, x1, y0, y1), random.choice(cores), cols.get(q, cq))
                n += 1
                t += w + (random.uniform(2.0, 4.0) if random.random() < 0.35 else 0.6)
            else:
                t += 3.0
    print("prédios comuns:", n, "torres:", len(TORRES), "escadas de agarrar:", len([o for o in bpy.data.objects if o.name.startswith("EscadaMao")]))

def etapa_limpar():
    raiz = bpy.data.collections.get("Centro")
    if raiz is None: return
    def todos(c):
        for o in list(c.objects): yield o
        for k in c.children: yield from todos(k)
    obs = list(todos(raiz))
    for o in obs: bpy.data.objects.remove(o, do_unlink=True)
    def rm(c):
        for k in list(c.children): rm(k)
        bpy.data.collections.remove(c)
    rm(raiz)
    for me in list(bpy.data.meshes):
        if me.users == 0: bpy.data.meshes.remove(me)
    PALMAS.clear(); ARV_N[0] = 0; PRED_N[0] = 0; ocup[:] = False; ARV_MASK[:] = False
    print("limpo:", len(obs))

mats()
for et in ETAPAS:
    print("== etapa", et)
    {"limpar": etapa_limpar, "chao": etapa_chao, "ruas": etapa_ruas, "sinalizacao": etapa_sinalizacao, "calcadas": etapa_calcadas,
     "canteiros": etapa_canteiros, "quadras": etapa_quadras, "postes": etapa_postes, "arvores": etapa_arvores}[et]()
bpy.context.view_layer.update()
print("objetos:", len(bpy.data.objects))
