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
    M["vidro_transp"] = mat("Vidro_vitrine_transp", hexc("#bcd6e6"), 0.05, 0.0, 0.22)
    M["piso_madeira"] = mat("Piso_madeira", hexc("#9a6a43"), 0.6)
    M["piso_porcelanato"] = mat("Piso_porcelanato", hexc("#e8e5df"), 0.3)
    M["piso_xadrez"] = mat("Piso_xadrez", hexc("#d0c4bb"), 0.5)
    M["piso_cimento"] = mat("Piso_cimento", hexc("#9c9a94"), 0.8)
    M["tatame"] = mat("Tatame", hexc("#3f7d4e"), 0.9)
    M["degrau"] = mat("Degrau_concreto", hexc("#bfb8ab"), 0.9)
    M["rota"] = mat("Rota_travessia", hexc("#ff3b30"), 0.5)
    for k_, h_ in (("corredor", "#2f7bff"), ("abrigo", "#36c26b"), ("esquina", "#ff8a1f")):
        M["vento_" + k_] = mat("Vento_" + k_, hexc(h_), 0.5, 0.0, 0.25)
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

# ---------------------------------------------------------------- árvores dos assets (Elementos Cenario/Arvores)
ARV_N = [0]
def planta_arvore(tipo, x, y, c):
    """palmeira -> ArvGLB_palmeira; árvore -> ArvGLB_folhas ou ArvGLB_copa (malhas únicas, base em z=0)."""
    if tipo == "palmeira": me = bpy.data.meshes.get("ArvGLB_palmeira")
    else: me = bpy.data.meshes.get(random.choice(["ArvGLB_folhas", "ArvGLB_copa"]))
    if me is None: return None
    ARV_N[0] += 1
    ob = bpy.data.objects.new(f"{'Palmeira' if tipo == 'palmeira' else 'Arvore'}_{ARV_N[0]:03d}", me)
    s = random.uniform(0.85, 1.15)
    ob.location = (x, y, ALT_CALCADA); ob.rotation_euler = (0, 0, random.uniform(0, 6.28)); ob.scale = (s, s, s)
    c.objects.link(ob); marca(ocup, x - 0.4, x + 0.4, y - 0.4, y + 0.4)
    return ob

# ---------------------------------------------------------------- texturas realistas (PBR do próprio Unity: Assets/PipaVerse/Texturas)
TEX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Texturas"
# material -> (textura, tamanho do ladrilho em m, tinta? (multiplica a cor pela textura), rugosidade fixa se não tiver mapa)
TEX_MAT = {
    "Asfalto": ("asfalto", 6.0, False), "Terreno": ("grama", 4.0, False), "Calcada_mosaico": ("pedra_calcada", 2.5, False),
    "Meio_fio": ("concreto", 1.5, False), "Grama_canteiro": ("grama", 3.0, False),
    "Laje_cobertura": ("laje", 3.0, True), "Concreto_claro": ("muro", 3.0, True), "Telha_laranja": ("telha_ceramica", 2.0, False),
    "Porta_madeira": ("madeira", 1.5, False), "Esquadria": ("laje", 1.0, True), "Esquadria_escura": ("metal_pintado", 1.0, True),
    "Metal_grade": ("metal_pintado", 1.0, True), "Cupula_laranja": ("telha_ceramica", 1.5, True), "Faixa_verde_torre": ("metal_pintado", 2.0, True),
    "Parede_torre_cinza": ("reboco", 3.0, True), "Parede_torre_bege": ("reboco", 3.0, True),
    "Piso_madeira": ("madeira", 1.2, False), "Piso_porcelanato": ("porcelanato", 1.2, False), "Piso_xadrez": ("piso_xadrez", 1.6, False),
    "Piso_cimento": ("concreto", 2.0, True), "Degrau_concreto": ("concreto", 1.0, True), "Tatame": ("piso_loja", 2.0, True), "Caixa_dagua": ("metal_pintado", 1.0, True),
}
for i in range(10): TEX_MAT[f"Parede_{i}"] = ("reboco", 3.0, True)
EXT = {"porcelanato": ".png"}

def img(nome, cor=True):
    for ext in (EXT.get(nome, ".jpg"), ".png", ".jpg"):
        p = os.path.join(TEX, f"{nome}_{'cor' if cor else ''}{ext}") if cor else None
        if p and os.path.exists(p): break
    return p

def carrega(caminho, cor):
    if not caminho or not os.path.exists(caminho): return None
    im = bpy.data.images.load(caminho, check_existing=True)
    if not cor: im.colorspace_settings.name = 'Non-Color'
    return im

def material_pbr(m, base, tile, tinta):
    """Monta Principled com cor (× tinta), normal e rugosidade. Mantém m.diffuse_color e grava m['tile'] (m) e m['textura']."""
    cor = carrega(os.path.join(TEX, f"{base}_cor{EXT.get(base, '.jpg')}"), True)
    if cor is None: print("sem textura", base); return
    nor = carrega(os.path.join(TEX, f"{base}_normal{EXT.get(base, '.jpg')}"), False)
    rug = carrega(os.path.join(TEX, f"{base}_rugosidade{EXT.get(base, '.jpg')}"), False)
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (600, 0)
    bs = nt.nodes.new("ShaderNodeBsdfPrincipled"); bs.location = (300, 0)
    nt.links.new(bs.outputs[0], out.inputs[0])
    uv = nt.nodes.new("ShaderNodeUVMap"); uv.location = (-700, 0)
    tc = nt.nodes.new("ShaderNodeTexImage"); tc.image = cor; tc.location = (-400, 200); nt.links.new(uv.outputs[0], tc.inputs[0])
    tint = tuple(m.diffuse_color[:3])
    if tinta:
        # tinta = cor desejada / cor média da textura (limitada a 1, como no URP)
        media = TEX_MEDIA.get(base, 0.8)
        t3 = tuple(min(1.0, c / media) for c in tint)
        mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.location = (0, 200)
        mix.inputs[0].default_value = 1.0
        nt.links.new(tc.outputs[0], mix.inputs[6]); mix.inputs[7].default_value = (*t3, 1)
        nt.links.new(mix.outputs[2], bs.inputs["Base Color"])
        m["tinta"] = list(t3)
    else:
        nt.links.new(tc.outputs[0], bs.inputs["Base Color"])
    if nor:
        tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = nor; tn.location = (-400, -350); nt.links.new(uv.outputs[0], tn.inputs[0])
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.location = (0, -350); nt.links.new(tn.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], bs.inputs["Normal"])
    if rug:
        tr = nt.nodes.new("ShaderNodeTexImage"); tr.image = rug; tr.location = (-400, -50); nt.links.new(uv.outputs[0], tr.inputs[0])
        nt.links.new(tr.outputs[0], bs.inputs["Roughness"])
    else:
        bs.inputs["Roughness"].default_value = m.roughness
    bs.inputs["Metallic"].default_value = m.metallic
    m["tile"] = tile; m["textura"] = base

TEX_MEDIA = {}
def media_textura(base):
    """Cor média (cinza) da textura, lida de uma versão reduzida."""
    p = os.path.join(TEX, f"{base}_cor{EXT.get(base, '.jpg')}")
    im = bpy.data.images.load(p, check_existing=True)
    t = im.copy(); t.scale(32, 32)
    px = np.empty(32 * 32 * 4, np.float32); t.pixels.foreach_get(px); bpy.data.images.remove(t)
    return float(px.reshape(-1, 4)[:, :3].mean())

def vidro(m, rough=0.04, alpha=1.0):
    nt = m.node_tree; bs = nt.nodes.get("Principled BSDF") or [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    bs.inputs["Roughness"].default_value = rough; bs.inputs["Metallic"].default_value = 0.0
    bs.inputs["Specular IOR Level"].default_value = 0.8 if "Specular IOR Level" in bs.inputs else 0.5
    if "Coat Weight" in bs.inputs: bs.inputs["Coat Weight"].default_value = 0.4
    if alpha < 1:
        bs.inputs["Alpha"].default_value = alpha; m.surface_render_method = 'BLENDED'; m.use_backface_culling = False

def uv_metros(ob):
    """UV por projeção de cubo em metros (espaço do objeto), dividida pelo ladrilho do material da face."""
    me = ob.data
    if not me.polygons: return
    mats = me.materials
    tiles = np.array([(m.get("tile", 0.0) if m else 0.0) for m in mats] or [0.0], np.float32)
    if not tiles.any(): return
    nv = len(me.vertices); co = np.empty(nv * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    np_ = len(me.polygons)
    nor = np.empty(np_ * 3, np.float32); me.polygons.foreach_get("normal", nor); nor = np.abs(nor.reshape(-1, 3))
    ls = np.empty(np_, np.int32); me.polygons.foreach_get("loop_start", ls)
    lt = np.empty(np_, np.int32); me.polygons.foreach_get("loop_total", lt)
    mi = np.empty(np_, np.int32); me.polygons.foreach_get("material_index", mi)
    nl = len(me.loops); lv = np.empty(nl, np.int32); me.loops.foreach_get("vertex_index", lv)
    eixo = np.argmax(nor, 1)                         # 0: x dominante, 1: y, 2: z
    poly_de_loop = np.repeat(np.arange(np_), lt)
    e = eixo[poly_de_loop]; p = co[lv]
    t = tiles[np.clip(mi[poly_de_loop], 0, len(tiles) - 1)]; t[t == 0] = 1.0
    u = np.where(e == 0, p[:, 1], p[:, 0]); v = np.where(e == 2, p[:, 1], p[:, 2])
    uv = np.stack([u / t, v / t], 1).astype(np.float32).ravel()
    lay = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    lay.data.foreach_set("uv", uv)

def etapa_texturas():
    for nome, (base, tile, tinta) in TEX_MAT.items():
        m = bpy.data.materials.get(nome)
        if m is None: continue
        if tinta and base not in TEX_MEDIA: TEX_MEDIA[base] = media_textura(base)
        material_pbr(m, base, tile, tinta)
    for n in ("Vidro_janela", "Vidro_torre_escura", "Vidro_vitrine"): vidro(bpy.data.materials[n])
    vidro(bpy.data.materials["Vidro_vitrine_transp"], 0.02, 0.22)
    for n in ("Faixa_branca", "Faixa_amarela"):
        bs = bpy.data.materials[n].node_tree.nodes["Principled BSDF"]; bs.inputs["Roughness"].default_value = 0.7
    raiz = bpy.data.collections["Centro"]; n = 0
    for ob in raiz.all_objects:
        if ob.type == 'MESH' and ob.data.users == 1 and any(m and "tile" in m for m in ob.data.materials):
            uv_metros(ob); n += 1
    print("texturas aplicadas; objetos com UV em metros:", n)

def etapa_ceu():
    """Céu de referência (Texturas gratuitas/ceu) + sol, só para ver no Blender; não vai para o Unity."""
    w = bpy.data.worlds.get("Ceu_Centro") or bpy.data.worlds.new("Ceu_Centro"); w.use_nodes = True
    nt = w.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputWorld"); bg = nt.nodes.new("ShaderNodeBackground"); env = nt.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(r"D:\Pipa Verse\Pipa-Verse\Texturas gratuitas\ceu\kloofendal_48d_partly_cloudy_puresky.jpg", check_existing=True)
    nt.links.new(env.outputs[0], bg.inputs[0]); nt.links.new(bg.outputs[0], out.inputs[0]); bg.inputs[1].default_value = 1.0
    bpy.context.scene.world = w
    sol = bpy.data.objects.get("Sol_Centro")
    if sol is None:
        ld = bpy.data.lights.new("Sol_Centro", 'SUN'); sol = bpy.data.objects.new("Sol_Centro", ld); bpy.context.scene.collection.objects.link(sol)
    sol.data.energy = 2.5; sol.data.angle = 0.02; sol.rotation_euler = (math.radians(45), 0, math.radians(35))
    sc = bpy.context.scene; sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
    bg.inputs[1].default_value = 0.6
    # luz dentro das lojas (só para ver no Blender)
    cl = col("Luzes_interiores", col("Centro"))
    for o in list(cl.objects): bpy.data.objects.remove(o, do_unlink=True)
    for e in [o for o in bpy.data.objects if o.get("interior")]:
        pl = json.loads(e["planta"])
        for i, f in enumerate((0.3, 0.7)):
            ld = bpy.data.lights.new(f"Luz_{e['interior']}_{i}", 'POINT'); ld.energy = 600; ld.color = (1.0, 0.92, 0.8); ld.shadow_soft_size = 0.3
            lo = bpy.data.objects.new(ld.name, ld); cl.objects.link(lo)
            lo.location = (pl["x0"] + (pl["x1"] - pl["x0"]) * f, (pl["y0"] + pl["y1"]) / 2, ALT_CALCADA + H_TERREO - 0.6)
    print("céu ok")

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
    """Prédio comum (2–10 andares): corpo, janelas, térreo comercial, sacadas, cobertura, escada de agarrar e interior (se sorteado)."""
    PRED_N[0] += 1; nome = f"Predio_Q{q}_{PRED_N[0]:03d}"
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    X0, X1, Y0, Y1 = x0 - cx, x1 - cx, y0 - cy, y1 - cy
    e = empty(nome, (cx, cy, ALT_CALCADA), colecao)
    H = H_TERREO + H_PISO * (andares - 1)
    telha = andares <= 3 and random.random() < 0.45
    pm = M[cor]
    interior = slot_interior(cx, cy, x0, x1, y0, y1, lados, andares)      # (nome, lado_frente) ou None
    if interior: telha = False
    def centro_lado(l):
        Lw = (X1 - X0) if l in "SN" else (Y1 - Y0); u0_ = X0 if l in "SN" else Y0
        return [u0_ + Lw / 2] if l in lados else []
    esc = None
    if not telha and (andares >= 4 or random.random() < 0.5):
        esc = escolhe_escada(lados, X0, X1, Y0, Y1, cx, cy, 0.0, centro_lado, evitar_lado=(interior[1] if interior else None))
    def perto(l, u, d=1.1): return bool(esc) and esc[0] == l and abs(u - esc[1]) < d
    # ---- corpo
    m = Malha()
    if interior:
        m.box(X0, X1, Y0, Y1, H_TERREO, H, 0, topo=False, fundo=True)            # andares de cima; teto da loja embaixo
        terreo_com_vaos(m, interior[1], X0, X1, Y0, Y1, 0)
    else:
        m.box(X0, X1, Y0, Y1, 0, H, 0, topo=telha)
    if not telha:
        m.quad_z(X0, X1, Y0, Y1, H + 0.001, 1)
        platibanda(m, X0, X1, Y0, Y1, H, H_PLATIBANDA, 0, esc)
    m.objeto("Corpo", [pm, M["laje"]], colecao, pai=e)
    if esc: poe_escada(esc, X0, X1, Y0, Y1, H, colecao, e, 0.0)
    # ---- fachadas
    mj = Malha(); comercio = Malha(); told = Malha(); sac = Malha()
    tem_sacada = andares >= 4 and random.random() < 0.45
    mi_esq = 0 if random.random() < 0.7 else 2
    for lado in "SNOL":
        L = (X1 - X0) if lado in "SN" else (Y1 - Y0)
        u0 = X0 if lado in "SN" else Y0
        n = max(1, int((L - 1.2) / 2.3)); passo = L / n
        rua = lado in lados
        for a in range(andares):
            if a == 0:
                if interior and lado == interior[1]:
                    continue                                   # frente da loja com interior: vãos reais (terreo_com_vaos)
                if rua:
                    nv = max(1, int(L / 4.5)); pv = L / nv
                    um = u0 + L / 2
                    for k in range(nv):
                        u = u0 + pv * (k + 0.5); w = pv - 0.8
                        if perto(lado, u, w / 2 + 0.8): continue
                        if abs(u - um) < (w / 2 + 0.9):
                            for uu, ww in ((um - 0.9 - (um - 0.9 - (u - w / 2)) / 2, um - 0.9 - (u - w / 2)), (um + 0.9 + ((u + w / 2) - um - 0.9) / 2, (u + w / 2) - um - 0.9)):
                                if ww > 0.8: janela(comercio, lado, uu, 0.5, ww, 3.0, X0, X1, Y0, Y1, 2, 1, peit=False)
                            continue
                        janela(comercio, lado, u, 0.5, w, 3.0, X0, X1, Y0, Y1, 2, 1, peit=False)
                        if random.random() < 0.6: toldo(told, lado, u, w, X0, X1, Y0, Y1)
                    nome_p = "AbGLB_porta_predio" if andares >= 4 else "AbGLB_porta_loja"
                    if ref_mesh(nome_p):
                        px_, py_ = ponto_lado(lado, um, X0, X1, Y0, Y1, 0.06)
                        instancia("Porta", ref_mesh(nome_p), colecao, (px_, py_, 0.0), ROT[lado], 1.0, e)
                        for sgn in (-1, 1):
                            pl = ref_mesh(random.choice(["PlantaGLB_dypsis", "PlantaGLB_strelitzia_lite", "PlantaGLB_yucca_lite"]))
                            if pl and random.random() < 0.5 and not perto(lado, um + sgn * 1.3, 0.9):
                                vx, vy = ponto_lado(lado, um + sgn * 1.3, X0, X1, Y0, Y1, 0.55)
                                instancia("Vaso", pl, colecao, (vx, vy, 0.0), random.uniform(0, 6.28), 0.9, e)
                else:
                    for k in range(n):
                        u = u0 + passo * (k + 0.5)
                        if perto(lado, u): continue
                        if interior: continue                          # paredes laterais da loja: cegas por dentro
                        janela(mj, lado, u, 1.3, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)
            else:
                z = H_TERREO + H_PISO * (a - 1)
                for k in range(n):
                    u = u0 + passo * (k + 0.5)
                    if perto(lado, u, 1.1 if not tem_sacada else 1.9): continue
                    if tem_sacada and rua and k % 2 == 0 and passo > 2.6:
                        janela(mj, lado, u, z + 0.05, 1.4, 2.2, X0, X1, Y0, Y1, mi_esq, 1, peit=False)
                        sacada(sac, lado, u, z, min(2.4, passo - 0.3), X0, X1, Y0, Y1)
                    else:
                        janela(mj, lado, u, z + 1.0, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)
    mj.objeto("Janelas", [M["esquadria"], M["vidro"], M["esquadria_escura"]], colecao, pai=e)
    comercio.objeto("Terreo_lojas", [M["esquadria"], M["vidro_claro"], M["esquadria_escura"], M["porta"]], colecao, pai=e)
    told.objeto("Toldos", [M[f"toldo{random.randrange(6)}"]], colecao, pai=e)
    sac.objeto("Sacadas", [M["concreto"], M["metal"]], colecao, pai=e)
    if interior: monta_interior(interior[0], interior[1], X0, X1, Y0, Y1, colecao, e, pm)
    # ---- cobertura
    if telha:
        telhado(X0, X1, Y0, Y1, H, colecao, e)
    else:
        mk = Malha(); w = min(3.5, (X1 - X0) * 0.35); d = min(3.5, (Y1 - Y0) * 0.35)
        ocupados = []
        if esc:
            gx, gy = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, -1.2); ocupados.append((gx - 1.3, gx + 1.3, gy - 1.3, gy + 1.3))
        for _ in range(30):
            kx = random.uniform(X0 + 1.0, X1 - 1.0 - w); ky = random.uniform(Y0 + 1.0, Y1 - 1.0 - d)
            if all(not (a_ - w < kx < b_ and c_ - d < ky < d_) for a_, b_, c_, d_ in ocupados): break
        mk.box(kx, kx + w, ky, ky + d, H, H + 2.6, 0)
        mk.objeto("CasaMaquinas", [pm], colecao, pai=e)
        ocupados.append((kx, kx + w, ky, ky + d))
        caixa_glb(colecao, e, H, ocupados, X0, X1, Y0, Y1)
    marca(ocup, x0, x1, y0, y1)
    e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares))
    if interior: e["interior"] = interior[0]
    return e

# ---------------------------------------------------------------- peças comuns de fachada
def toldo(told, lado, u, w, X0, X1, Y0, Y1):
    zt0, zt1 = 3.55, 3.95; sai = 1.1; mi = 0
    if lado == "S": told.quad((u - w / 2, Y0 - sai, zt0), (u + w / 2, Y0 - sai, zt0), (u + w / 2, Y0, zt1), (u - w / 2, Y0, zt1), mi)
    elif lado == "N": told.quad((u + w / 2, Y1 + sai, zt0), (u - w / 2, Y1 + sai, zt0), (u - w / 2, Y1, zt1), (u + w / 2, Y1, zt1), mi)
    elif lado == "O": told.quad((X0 - sai, u + w / 2, zt0), (X0 - sai, u - w / 2, zt0), (X0, u - w / 2, zt1), (X0, u + w / 2, zt1), mi)
    else: told.quad((X1 + sai, u - w / 2, zt0), (X1 + sai, u + w / 2, zt0), (X1, u + w / 2, zt1), (X1, u - w / 2, zt1), mi)

def sacada(sac, lado, u, z, ws, X0, X1, Y0, Y1):
    d = 1.2
    if lado == "S": sac.box(u - ws / 2, u + ws / 2, Y0 - d, Y0, z - 0.15, z, 0); sac.box(u - ws / 2, u + ws / 2, Y0 - d, Y0 - d + 0.05, z, z + 1.05, 1); sac.box(u - ws / 2, u - ws / 2 + 0.05, Y0 - d, Y0, z, z + 1.05, 1); sac.box(u + ws / 2 - 0.05, u + ws / 2, Y0 - d, Y0, z, z + 1.05, 1)
    elif lado == "N": sac.box(u - ws / 2, u + ws / 2, Y1, Y1 + d, z - 0.15, z, 0); sac.box(u - ws / 2, u + ws / 2, Y1 + d - 0.05, Y1 + d, z, z + 1.05, 1); sac.box(u - ws / 2, u - ws / 2 + 0.05, Y1, Y1 + d, z, z + 1.05, 1); sac.box(u + ws / 2 - 0.05, u + ws / 2, Y1, Y1 + d, z, z + 1.05, 1)
    elif lado == "O": sac.box(X0 - d, X0, u - ws / 2, u + ws / 2, z - 0.15, z, 0); sac.box(X0 - d, X0 - d + 0.05, u - ws / 2, u + ws / 2, z, z + 1.05, 1); sac.box(X0 - d, X0, u - ws / 2, u - ws / 2 + 0.05, z, z + 1.05, 1); sac.box(X0 - d, X0, u + ws / 2 - 0.05, u + ws / 2, z, z + 1.05, 1)
    else: sac.box(X1, X1 + d, u - ws / 2, u + ws / 2, z - 0.15, z, 0); sac.box(X1 + d - 0.05, X1 + d, u - ws / 2, u + ws / 2, z, z + 1.05, 1); sac.box(X1, X1 + d, u - ws / 2, u - ws / 2 + 0.05, z, z + 1.05, 1); sac.box(X1, X1 + d, u + ws / 2 - 0.05, u + ws / 2, z, z + 1.05, 1)

def telhado(X0, X1, Y0, Y1, H, colecao, e):
    mt = Malha(); b = 0.6; zr = H; L_, W_ = (X1 - X0), (Y1 - Y0)
    hr = min(L_, W_) * 0.32
    A, B, C, D = (X0 - b, Y0 - b, zr), (X1 + b, Y0 - b, zr), (X1 + b, Y1 + b, zr), (X0 - b, Y1 + b, zr)
    if L_ >= W_:
        R0, R1 = (X0 + W_ / 2, (Y0 + Y1) / 2, zr + hr), (X1 - W_ / 2, (Y0 + Y1) / 2, zr + hr)
        mt.quad(A, B, R1, R0, 0); mt.quad(C, D, R0, R1, 0); mt.tri(B, C, R1, 0); mt.tri(D, A, R0, 0)
    else:
        R0, R1 = ((X0 + X1) / 2, Y0 + L_ / 2, zr + hr), ((X0 + X1) / 2, Y1 - L_ / 2, zr + hr)
        mt.quad(B, C, R1, R0, 0); mt.quad(D, A, R0, R1, 0); mt.tri(A, B, R0, 0); mt.tri(C, D, R1, 0)
    mt.quad(D, C, B, A, 1)
    mt.objeto("Telhado", [M["telha"], M["concreto"]], colecao, pai=e)

def platibanda(m, X0, X1, Y0, Y1, H, hp, mi, esc, t_=0.2):
    """Mureta da cobertura; com escada de agarrar, vão de 0,62 m no eixo da escada."""
    for lado in "SNOL":
        if lado in "SN":
            ya, yb = (Y0, Y0 + t_) if lado == "S" else (Y1 - t_, Y1); pecas = [(X0, X1)]
        else:
            xa, xb = (X0, X0 + t_) if lado == "O" else (X1 - t_, X1); pecas = [(Y0 + t_, Y1 - t_)]
        if esc and esc[0] == lado:
            a, b = pecas[0]; pecas = [(a, esc[1] - 0.31), (esc[1] + 0.31, b)]
        for a, b in pecas:
            if b - a < 0.05: continue
            if lado in "SN": m.box(a, b, ya, yb, H, H + hp, mi)
            else: m.box(xa, xb, a, b, H, H + hp, mi)

# ---------------------------------------------------------------- escadas de agarrar
def escolhe_escada(lados, X0, X1, Y0, Y1, cx, cy, fora, evitar_u=None, evitar_lado=None, larg_livre=0.7):
    """Lado + posição da escada com 2 m livres na frente (cai para 1,2 m). Prefere lado sem rua."""
    for prof in (2.0, 1.2):
        for lado in sorted("SNOL", key=lambda l: (l == evitar_lado, l in lados, random.random())):
            if lado == evitar_lado: continue
            Lw = (X1 - X0) if lado in "SN" else (Y1 - Y0)
            if Lw < 4: continue
            u0 = X0 if lado in "SN" else Y0
            for frac in random.sample([0.2, 0.8, 0.33, 0.67, 0.12, 0.88], 6):
                u = u0 + Lw * frac
                if u - u0 < 1.2 or u0 + Lw - u < 1.2: continue
                if evitar_u and any(abs(u - v) < 1.3 for v in evitar_u(lado)): continue
                ax, ay = ponto_lado(lado, u, X0, X1, Y0, Y1, fora + 0.3); bx, by = ponto_lado(lado, u, X0, X1, Y0, Y1, fora + prof)
                if lado in "SN": zx0, zx1, zy0, zy1 = cx + u - larg_livre, cx + u + larg_livre, cy + min(ay, by), cy + max(ay, by)
                else: zx0, zx1, zy0, zy1 = cx + min(ax, bx), cx + max(ax, bx), cy + u - larg_livre, cy + u + larg_livre
                if vazio(rua_mask, zx0, zx1, zy0, zy1) and vazio(ocup, zx0, zx1, zy0, zy1):
                    marca(ocup, zx0, zx1, zy0, zy1)
                    return (lado, u)
    ESC_FALHAS.append((round(cx, 1), round(cy, 1)))
    return None
ESC_FALHAS = []

def poe_escada(esc, X0, X1, Y0, Y1, H, colecao, e, fora):
    me_e = malha_escada_mao(H)
    if not me_e: return None
    ex, ey = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, fora)
    ob = instancia("EscadaMao", me_e, colecao, (ex, ey, 0.0), ROT[esc[0]], 1.0, e)
    ob["escada_mao"] = json.dumps(dict(lado=esc[0], topo=round(H + ALT_CALCADA, 3), chao=ALT_CALCADA, passo=0.25, afasta=0.18, meia_largura=0.22, vao_mureta=0.62))
    return ob

ESC_MAO = {}
def malha_escada_mao(H):
    """Escada de agarrar de altura H feita da malha de referência EscadaMao_4089 (8,58 m): montantes esticados,
    pé no chão, topo rente à laje, e o trecho de degraus+suportes repetido a cada 7,5 m (degrau 0,25 m, suporte 1,5 m)."""
    k = round(H, 2)
    if k in ESC_MAO: return ESC_MAO[k]
    src = bpy.data.meshes.get("EscadaMao_ref")
    if src is None: return None
    TOP, BASE, PX, PAREDE, P = 17.58, 9.0, -11.3851786, -52.391, 7.5
    V0 = [(v.co.x - PX, v.co.y - PAREDE, v.co.z) for v in src.vertices]
    V, F, MI = [], [], []
    def add(poly, fz):
        idx = []
        for i in poly.vertices:
            x, y, z = V0[i]; V.append((x, y, fz(z))); idx.append(len(V) - 1)
        F.append(tuple(idx)); MI.append(poly.material_index)
    for p in src.polygons:
        zs = [V0[i][2] for i in p.vertices]; c = sum(zs) / len(zs)
        if max(zs) - min(zs) > 2:                                   # montantes: pé no chão, topo na laje
            add(p, lambda z: (z - BASE) if z < BASE + 0.05 else (z - TOP + H))
        elif c < BASE + 0.2:                                        # sapata do pé
            add(p, lambda z: z - BASE)
        elif c > TOP - 0.2:                                         # arremate do topo
            add(p, lambda z: z - TOP + H)
        elif c > TOP - 0.2 - P:                                     # trecho periódico
            for j in range(int(H / P) + 2):
                dz = -TOP + H - j * P
                if min(zs) + dz < 0.2: continue
                add(p, lambda z, dz=dz: z + dz)
    me = bpy.data.meshes.new(f"EscadaMao_H{k:.2f}"); me.from_pydata(V, [], F)
    for m_ in src.materials: me.materials.append(m_)
    me.polygons.foreach_set("material_index", MI); me.validate(); me.update()
    ESC_MAO[k] = me; return me

# ---------------------------------------------------------------- torres
def torre(t, q, colecao):
    PRED_N[0] += 1
    x0, x1, y0, y1 = t["x0"], t["x1"], t["y0"], t["y1"]; andares = t["andares"]; est = t["estilo"]
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; X0, X1, Y0, Y1 = x0 - cx, x1 - cx, y0 - cy, y1 - cy
    e = empty(f"Torre_{t['nome']}", (cx, cy, ALT_CALCADA), colecao)
    hp = 3.3; H = H_TERREO + hp * (andares - 1); HP = 1.2
    lados = lados_rua(x0, x1, y0, y1)
    FAIXA = 0.15                                   # faixa de parede lisa atrás da escada (cobre vidros e montantes)
    if est == "redonda":
        torre_redonda(t, X0, X1, Y0, Y1, cx, cy, H, hp, andares, lados, colecao, e)
        marca(ocup, x0, x1, y0, y1)
        e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares, redonda=True))
        return e
    # posições a evitar: pilastras (a cada 6 m) e meio da fachada (porta)
    def evitar(l):
        L = (X1 - X0) if l in "SN" else (Y1 - Y0); u0 = X0 if l in "SN" else Y0
        r = [u0 + L / 2]
        if est in ("bege_bandas", "vidro_cinza"):
            n = max(1, int(L / 6.0)); r += [u0 + L * k / n for k in range(1, n)]
        return r
    esc = escolhe_escada(lados, X0, X1, Y0, Y1, cx, cy, FAIXA + 1.5, evitar)    # 1,5 m = marquise
    def perto(l, u, d=0.95): return bool(esc) and esc[0] == l and abs(u - esc[1]) < d
    if est == "vidro_escuro":
        pm = M["cinza_torre"]
        m = Malha(); m.box(X0, X1, Y0, Y1, 0, H, 1, topo=False); m.quad_z(X0, X1, Y0, Y1, H, 0)
        platibanda(m, X0, X1, Y0, Y1, H, HP, 2, esc)
        m.objeto("Corpo", [M["laje"], M["vidro_escuro"], pm], colecao, pai=e)
        mg = Malha()
        for a in range(andares + 1):
            z = H_TERREO + hp * (a - 1) if a >= 1 else 0
            mg.box(X0 - 0.05, X1 + 0.05, Y0 - 0.05, Y1 + 0.05, z - 0.02, z + 0.12, 0, fundo=True)
        for lado in "SNOL":
            L = (X1 - X0) if lado in "SN" else (Y1 - Y0); n = max(2, int(L / 2.4))
            for k in range(1, n):
                u = (X0 if lado in "SN" else Y0) + L * k / n
                if lado == "S": mg.box(u - 0.05, u + 0.05, Y0 - 0.06, Y0, 0, H, 0)
                elif lado == "N": mg.box(u - 0.05, u + 0.05, Y1, Y1 + 0.06, 0, H, 0)
                elif lado == "O": mg.box(X0 - 0.06, X0, u - 0.05, u + 0.05, 0, H, 0)
                else: mg.box(X1, X1 + 0.06, u - 0.05, u + 0.05, 0, H, 0)
        mg.objeto("Montantes", [M["esquadria"]], colecao, pai=e)
    else:
        pm = {"bege_bandas": M["bege_torre"], "vidro_cinza": M["cinza_torre"], "cinza_janelas": M["cinza_torre"]}[est]
        m = Malha(); m.box(X0, X1, Y0, Y1, 0, H, 0, topo=False); m.quad_z(X0, X1, Y0, Y1, H, 1)
        platibanda(m, X0, X1, Y0, Y1, H, HP, 0, esc)
        m.objeto("Corpo", [pm, M["laje"]], colecao, pai=e)
        mj = Malha()
        for lado in "SNOL":
            L = (X1 - X0) if lado in "SN" else (Y1 - Y0); u0 = X0 if lado in "SN" else Y0
            if est == "cinza_janelas":
                n = max(1, int((L - 1.0) / 2.0)); passo = L / n
                for a in range(1, andares):
                    z = H_TERREO + hp * (a - 1) + 0.9
                    for k in range(n):
                        u = u0 + passo * (k + 0.5)
                        if not perto(lado, u, 1.4): janela(mj, lado, u, z, 1.3, 1.6, X0, X1, Y0, Y1, 0, 1)
            else:
                for a in range(1, andares):
                    z = H_TERREO + hp * (a - 1) + 0.9; h = 1.7
                    ya, yb = Y0 - 0.02, Y1 + 0.02; xa, xb = X0 - 0.02, X1 + 0.02
                    if lado == "S": mj.quad((X0 + 0.5, ya, z), (X1 - 0.5, ya, z), (X1 - 0.5, ya, z + h), (X0 + 0.5, ya, z + h), 1)
                    elif lado == "N": mj.quad((X1 - 0.5, yb, z), (X0 + 0.5, yb, z), (X0 + 0.5, yb, z + h), (X1 - 0.5, yb, z + h), 1)
                    elif lado == "O": mj.quad((xa, Y1 - 0.5, z), (xa, Y0 + 0.5, z), (xa, Y0 + 0.5, z + h), (xa, Y1 - 0.5, z + h), 1)
                    else: mj.quad((xb, Y0 + 0.5, z), (xb, Y1 - 0.5, z), (xb, Y1 - 0.5, z + h), (xb, Y0 + 0.5, z + h), 1)
                n = max(1, int(L / 6.0))
                for k in range(1, n):
                    u = u0 + L * k / n
                    if lado == "S": mj.box(u - 0.25, u + 0.25, Y0 - 0.3, Y0, 0, H + HP, 0)
                    elif lado == "N": mj.box(u - 0.25, u + 0.25, Y1, Y1 + 0.3, 0, H + HP, 0)
                    elif lado == "O": mj.box(X0 - 0.3, X0, u - 0.25, u + 0.25, 0, H + HP, 0)
                    else: mj.box(X1, X1 + 0.3, u - 0.25, u + 0.25, 0, H + HP, 0)
        mj.objeto("Janelas", [pm, M["vidro"], M["esquadria"]], colecao, pai=e)
    # térreo comercial
    com = Malha()
    for lado in "SNOL":
        if lado not in lados: continue
        L = (X1 - X0) if lado in "SN" else (Y1 - Y0); u0 = X0 if lado in "SN" else Y0
        nv = max(1, int(L / 5.0)); pv = L / nv
        for k in range(nv):
            u = u0 + pv * (k + 0.5)
            if perto(lado, u, (pv - 1.0) / 2 + 0.9): continue
            janela(com, lado, u, 0.4, pv - 1.0, 3.2, X0, X1, Y0, Y1, 2, 1, peit=False)
    com.objeto("Terreo_lojas", [M["esquadria"], M["vidro_claro"], M["esquadria_escura"]], colecao, pai=e)
    # marquise (cortada na escada) + faixa lisa + escada
    mq = Malha(); d = 1.5
    tiras = {"S": (X0 - d, X1 + d, Y0 - d, Y0), "N": (X0 - d, X1 + d, Y1, Y1 + d), "O": (X0 - d, X0, Y0, Y1), "L": (X1, X1 + d, Y0, Y1)}
    for l, (a, b, c, dd) in tiras.items():
        if esc and esc[0] == l:
            u = esc[1]
            if l in "SN": pecas = [(a, b, c, dd, u)]
            else: pecas = [(a, b, c, dd, u)]
            for a_, b_, c_, d_, u_ in pecas:
                if l in "SN":
                    mq.box(a_, u_ - 0.8, c_, d_, H_TERREO - 0.25, H_TERREO, 0, fundo=True); mq.box(u_ + 0.8, b_, c_, d_, H_TERREO - 0.25, H_TERREO, 0, fundo=True)
                else:
                    mq.box(a_, b_, c_, u_ - 0.8, H_TERREO - 0.25, H_TERREO, 0, fundo=True); mq.box(a_, b_, u_ + 0.8, d_, H_TERREO - 0.25, H_TERREO, 0, fundo=True)
        else:
            mq.box(a, b, c, dd, H_TERREO - 0.25, H_TERREO, 0, fundo=True)
    if esc:
        l, u = esc
        if l == "S": mq.box(u - 0.75, u + 0.75, Y0 - FAIXA, Y0, 0, H, 1)
        elif l == "N": mq.box(u - 0.75, u + 0.75, Y1, Y1 + FAIXA, 0, H, 1)
        elif l == "O": mq.box(X0 - FAIXA, X0, u - 0.75, u + 0.75, 0, H, 1)
        else: mq.box(X1, X1 + FAIXA, u - 0.75, u + 0.75, 0, H, 1)
        poe_escada(esc, X0, X1, Y0, Y1, H, colecao, e, FAIXA)
    mq.objeto("Marquise", [M["concreto"], pm], colecao, pai=e)
    kw, kd = min(6, (X1 - X0) * 0.4), min(5, (Y1 - Y0) * 0.4)
    ocupados = []
    if esc:
        gx, gy = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, -1.2); ocupados.append((gx - 1.3, gx + 1.3, gy - 1.3, gy + 1.3))
    for kx0, ky0 in ((X0 + 1.5, Y0 + 1.5), (X1 - 1.5 - kw, Y1 - 1.5 - kd), (X0 + 1.5, Y1 - 1.5 - kd), (X1 - 1.5 - kw, Y0 + 1.5)):
        if all(not (a_ - kw < kx0 < b_ and c_ - kd < ky0 < d_) for a_, b_, c_, d_ in ocupados): break
    mk = Malha(); mk.box(kx0, kx0 + kw, ky0, ky0 + kd, H, H + 3.0, 0)
    mk.objeto("CasaMaquinas", [pm], colecao, pai=e)
    ocupados.append((kx0, kx0 + kw, ky0, ky0 + kd))
    caixa_glb(colecao, e, H, ocupados, X0, X1, Y0, Y1)
    marca(ocup, x0, x1, y0, y1)
    e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares))
    return e

def torre_redonda(t, X0, X1, Y0, Y1, cx, cy, H, hp, andares, lados, colecao, e):
    r = min(X1 - X0, Y1 - Y0) / 2; n = 28
    # escada num dos 4 pontos cardeais: faixa plana de 2,5 m tangente ao cilindro, até r + 0,65 (passa a base comercial)
    FX = r + 0.65
    esc = escolhe_escada(lados, -FX, FX, -FX, FX, cx, cy, 0.0, lambda l: [])
    ang = {"S": -math.pi / 2, "N": math.pi / 2, "O": math.pi, "L": 0.0}
    def rot(x, y, l):        # do quadro "S" (escada em -Y) para o lado l
        a = ang[l] + math.pi / 2; c, s = math.cos(a), math.sin(a); return (x * c - y * s, x * s + y * c)
    def caixa_rot(m, xa, xb, ya, yb, za, zb, mi, l):
        cs = [rot(x, y, l) for x in (xa, xb) for y in (ya, yb)]
        m.box(min(p[0] for p in cs), max(p[0] for p in cs), min(p[1] for p in cs), max(p[1] for p in cs), za, zb, mi)
    m = Malha(); m.cil(0, 0, 0, H, r, r, n, 0, topo=False)
    m.cil(0, 0, H - 0.02, H - 0.01, r, r, n, 3, topo=True)                         # laje
    # mureta em segmentos; com escada, tira os segmentos no eixo e fecha com 2 peças deixando 0,62 m
    fase = (ang[esc[0]] - math.pi / n) if esc else 0.0
    for i in range(n):
        a0 = fase + 2 * math.pi * i / n; a1 = fase + 2 * math.pi * (i + 1) / n
        if esc and i == 0: continue
        p0 = (r * math.cos(a0), r * math.sin(a0)); p1 = (r * math.cos(a1), r * math.sin(a1))
        m.quad((p0[0], p0[1], H), (p1[0], p1[1], H), (p1[0], p1[1], H + 1.0), (p0[0], p0[1], H + 1.0), 0)
        q0 = (p0[0] * 0.97, p0[1] * 0.97); q1 = (p1[0] * 0.97, p1[1] * 0.97)
        m.quad((q1[0], q1[1], H), (q0[0], q0[1], H), (q0[0], q0[1], H + 1.0), (q1[0], q1[1], H + 1.0), 0)
        m.quad((p0[0], p0[1], H + 1.0), (p1[0], p1[1], H + 1.0), (q1[0], q1[1], H + 1.0), (q0[0], q0[1], H + 1.0), 0)
    m.cil(0, 0, 0, H_TERREO + 0.4, r + 0.6, r + 0.6, n, 2, topo=True)
    if esc:
        l = esc[0]; meia = r * math.sin(math.pi / n) + 0.15
        caixa_rot(m, -meia, meia, -FX, -(r - 0.6), 0, H, 2, l)                    # faixa lisa
        caixa_rot(m, -meia, -0.31, -FX, -(r - 0.6), H, H + 1.0, 2, l)              # mureta com vão de 0,62
        caixa_rot(m, 0.31, meia, -FX, -(r - 0.6), H, H + 1.0, 2, l)
    m.objeto("Corpo", [M["bege_torre"], M["vidro"], M["concreto"], M["laje"]], colecao, pai=e)
    mb = Malha()
    for a in range(1, andares):
        z = H_TERREO + hp * (a - 1) + 0.9
        mb.cil(0, 0, z, z + 1.6, r + 0.04, r + 0.04, n, 0, topo=False)
        mb.cil(0, 0, z + 1.6, z + 1.9, r + 0.12, r + 0.12, n, 1, topo=True, fundo=True)
    mb.objeto("Janelas_faixas", [M["vidro"], M["verde_torre"]], colecao, pai=e)
    mt = Malha(); r2 = r * 0.6
    mt.cil(0, 0, H, H + 4.0, r2, r2, 20, 0, topo=False)
    mt.cil(0, 0, H + 1.5, H + 3.2, r2 + 0.05, r2 + 0.05, 20, 2, topo=False)
    prev = None; nn = 20
    for k in range(7):
        an = (k / 6) * math.pi / 2; rr = r2 * math.cos(an); zz = H + 4.0 + r2 * 0.9 * math.sin(an)
        ring = [(rr * math.cos(2 * math.pi * i / nn), rr * math.sin(2 * math.pi * i / nn), zz) for i in range(nn)]
        if prev is not None:
            for i in range(nn):
                j = (i + 1) % nn
                if rr > 0.01: mt.quad(prev[i], prev[j], ring[j], ring[i], 1)
                else: mt.tri(prev[i], prev[j], (0, 0, zz), 1)
        prev = ring
    mt.objeto("Coroamento_cupula", [M["bege_torre"], M["cupula"], M["vidro"]], colecao, pai=e)
    if esc:
        px_, py_ = rot(0, -FX, esc[0])
        me_e = malha_escada_mao(H)
        ob = instancia("EscadaMao", me_e, colecao, (px_, py_, 0.0), ROT[esc[0]], 1.0, e)
        ob["escada_mao"] = json.dumps(dict(lado=esc[0], topo=round(H + ALT_CALCADA, 3), chao=ALT_CALCADA, passo=0.25, afasta=0.18, meia_largura=0.22, vao_mureta=0.62))

# ---------------------------------------------------------------- interiores
INT_SLOTS = ["LojaPipas", "LojaRoupas", "Lanchonete", "Oficina", "SedeLinhaFrente"]
INT_FEITOS = {}
AV_X0, AV_X1 = -10.92, 7.28      # meio-fio da avenida central
def slot_interior(cx, cy, x0, x1, y0, y1, lados, andares):
    W, D = x1 - x0, y1 - y0
    if W < 9 or D < 9: return None
    frente_av = None
    if "L" in lados and abs(x1 - (AV_X0 - CALCADA)) < 0.6: frente_av = "L"
    if "O" in lados and abs(x0 - (AV_X1 + CALCADA)) < 0.6: frente_av = "O"
    def ok(n): return n not in INT_FEITOS
    if ok("LojaPipas") and frente_av and 30 < cy < 140 and andares <= 7:
        INT_FEITOS["LojaPipas"] = (cx, cy); return ("LojaPipas", frente_av)
    if ok("LojaRoupas") and frente_av and -140 < cy < -15 and andares <= 7:
        INT_FEITOS["LojaRoupas"] = (cx, cy); return ("LojaRoupas", frente_av)
    if ok("Lanchonete") and len(lados) >= 2 and abs(cx) > 30 and andares <= 6:
        INT_FEITOS["Lanchonete"] = (cx, cy); return ("Lanchonete", sorted(lados)[0])
    if ok("Oficina") and not frente_av and lados and abs(cx) > 50 and cy < -20 and W * D >= 180 and andares <= 5:
        INT_FEITOS["Oficina"] = (cx, cy); return ("Oficina", sorted(lados)[0])
    if ok("SedeLinhaFrente") and lados and andares >= 5 and W >= 13 and D >= 12 and abs(cx) < 100 and abs(cy) < 120:
        INT_FEITOS["SedeLinhaFrente"] = (cx, cy); return ("SedeLinhaFrente", sorted(lados)[0])
    return None

def vaos_frente(lado, X0, X1, Y0, Y1):
    """Porta (1,6 × 2,6 m) no meio e duas vitrines (0,6–3,4 m de altura)."""
    L = (X1 - X0) if lado in "SN" else (Y1 - Y0); u0 = X0 if lado in "SN" else Y0; um = u0 + L / 2
    v = [(um - 0.8, um + 0.8, 0.0, 2.6, "porta")]
    if um - 1.4 - (u0 + 0.7) > 1.0: v.append((u0 + 0.7, um - 1.4, 0.6, 3.4, "vitrine"))
    if (u0 + L - 0.7) - (um + 1.4) > 1.0: v.append((um + 1.4, u0 + L - 0.7, 0.6, 3.4, "vitrine"))
    return v

def terreo_com_vaos(m, frente, X0, X1, Y0, Y1, mi, T=0.2):
    """Paredes do térreo (0..H_TERREO) com espessura T; na frente, vãos reais de porta e vitrines."""
    for lado in "SNOL":
        if lado in "SN":
            a, b = X0, X1; ya, yb = (Y0, Y0 + T) if lado == "S" else (Y1 - T, Y1)
        else:
            a, b = Y0 + T, Y1 - T; xa, xb = (X0, X0 + T) if lado == "O" else (X1 - T, X1)
        vaos = vaos_frente(lado, X0, X1, Y0, Y1) if lado == frente else []
        cortes = sorted({a, b} | {v[0] for v in vaos} | {v[1] for v in vaos})
        for u_a, u_b in zip(cortes[:-1], cortes[1:]):
            um = (u_a + u_b) / 2; zs = [(0.0, H_TERREO)]
            for v in vaos:
                if v[0] <= um <= v[1]:
                    zs = [(0.0, v[2]), (v[3], H_TERREO)]
            for z0, z1 in zs:
                if z1 - z0 < 0.01: continue
                if lado in "SN": m.box(u_a, u_b, ya, yb, z0, z1, mi)
                else: m.box(xa, xb, u_a, u_b, z0, z1, mi)

def monta_interior(tipo, F, X0, X1, Y0, Y1, colecao, e, pm):
    """Interior do térreo: piso, vidros das vitrines, batentes, luz e móveis de Elementos Lojas."""
    ci = col(f"Interior_{tipo}", colecao)
    T = 0.2
    piso = {"LojaPipas": "piso_madeira", "LojaRoupas": "piso_porcelanato", "Lanchonete": "piso_xadrez", "Oficina": "piso_cimento", "SedeLinhaFrente": "piso_madeira"}[tipo]
    mp = Malha(); mp.quad_z(X0 + T, X1 - T, Y0 + T, Y1 - T, 0.01, 0)
    mp.objeto("Piso", [M[piso]], ci, pai=e)
    # vidros (dupla face) e batentes
    mv = Malha(); mb = Malha()
    for a, b, z0, z1, tipo_v in vaos_frente(F, X0, X1, Y0, Y1):
        if F in "SN":
            y = (Y0 if F == "S" else Y1 - T) + T / 2
            if tipo_v == "vitrine":
                mv.quad((a, y, z0), (b, y, z0), (b, y, z1), (a, y, z1), 0); mv.quad((b, y, z0), (a, y, z0), (a, y, z1), (b, y, z1), 0)
            yy = (Y0 - 0.05, Y0 + T + 0.05) if F == "S" else (Y1 - T - 0.05, Y1 + 0.05)
            mb.box(a - 0.08, a, yy[0], yy[1], z0, z1, 0); mb.box(b, b + 0.08, yy[0], yy[1], z0, z1, 0); mb.box(a - 0.08, b + 0.08, yy[0], yy[1], z1, z1 + 0.08, 0)
            if tipo_v == "vitrine": mb.box(a - 0.08, b + 0.08, yy[0], yy[1], z0 - 0.08, z0, 0)
        else:
            x = (X0 if F == "O" else X1 - T) + T / 2
            if tipo_v == "vitrine":
                mv.quad((x, b, z0), (x, a, z0), (x, a, z1), (x, b, z1), 0); mv.quad((x, a, z0), (x, b, z0), (x, b, z1), (x, a, z1), 0)
            xx = (X0 - 0.05, X0 + T + 0.05) if F == "O" else (X1 - T - 0.05, X1 + 0.05)
            mb.box(xx[0], xx[1], a - 0.08, a, z0, z1, 0); mb.box(xx[0], xx[1], b, b + 0.08, z0, z1, 0); mb.box(xx[0], xx[1], a - 0.08, b + 0.08, z1, z1 + 0.08, 0)
            if tipo_v == "vitrine": mb.box(xx[0], xx[1], a - 0.08, b + 0.08, z0 - 0.08, z0, 0)
    mv.objeto("Vitrines_vidro", [M["vidro_transp"]], ci, pai=e)
    mb.objeto("Batentes", [M["esquadria_escura"]], ci, pai=e)
    # quadro da loja: s ao longo da frente (0..W), d da frente para o fundo (0..D)
    L = (X1 - X0) if F in "SN" else (Y1 - Y0); u0 = (X0 if F in "SN" else Y0) + T
    W = L - 2 * T; D = ((Y1 - Y0) if F in "SN" else (X1 - X0)) - 2 * T
    rf = ROT[F]                             # frente do móvel (-Y do modelo) olhando para a entrada
    def p(s, d):
        return ponto_lado(F, u0 + s, X0, X1, Y0, Y1, -(T + d))
    def poe(nome, s, d, z=0.0, giro=0.0, esc_=1.0):
        me = bpy.data.meshes.get("Movel_" + nome)
        if me is None: return None
        x, y = p(s, d)
        return instancia(nome.capitalize(), me, ci, (x, y, z), rf + giro, esc_, e)
    def caixa(nome, s, d, w, dd, h, mat_, z=0.0):
        """Caixa alinhada ao quadro da loja (bancada, mesa, armário, tatame)."""
        x, y = p(s, d); mm = Malha()
        if F in "SN": mm.box(x - w / 2, x + w / 2, y - dd / 2, y + dd / 2, z, z + h, 0)
        else: mm.box(x - dd / 2, x + dd / 2, y - w / 2, y + w / 2, z, z + h, 0)
        return mm.objeto(nome, [M[mat_]], ci, pai=e)
    def mesa(s, d, w=0.8, dd=0.8, h=0.75):
        x, y = p(s, d); mm = Malha()
        mm.box(x - w / 2, x + w / 2, y - dd / 2, y + dd / 2, h - 0.04, h, 0)
        for sx in (-1, 1):
            for sy in (-1, 1):
                mm.box(x + sx * (w / 2 - 0.08) - 0.03, x + sx * (w / 2 - 0.08) + 0.03, y + sy * (dd / 2 - 0.08) - 0.03, y + sy * (dd / 2 - 0.08) + 0.03, 0, h - 0.04, 1)
        return mm.objeto("Mesa", [M["porta"], M["metal"]], ci, pai=e)
    # luz e ventilador no teto (todos)
    for s_ in (W * 0.3, W * 0.7):
        poe("lampada", s_, D * 0.5, H_TERREO - 0.5)
    poe("ventilador", W * 0.5, D * 0.45, H_TERREO - 0.65)
    poe("relogio", 0.05, D * 0.5, 2.4, -math.pi / 2)
    if tipo == "LojaPipas":
        caixa("Balcao_base", W * 0.5, D - 1.4, 2.4, 0.7, 1.0, "porta"); poe("caixa_registradora", W * 0.5 - 0.6, D - 1.4, 1.0); poe("radio", W * 0.5 + 0.7, D - 1.4, 1.0)
        poe("painel_perfurado", W * 0.25, D - 0.05, 0.6, math.pi / 2)
        poe("painel_perfurado", W * 0.75, D - 0.05, 0.6, math.pi / 2)
        for i, s_ in enumerate((0.8, 1.6, 2.4)):
            poe("cesto_redondo", s_, D * 0.35); poe("varetas_bambu", s_, D * 0.35, 0.05)
        mesa(W - 1.5, D * 0.4, 1.6, 0.9, 0.85); poe("papel_seda", W - 1.5, D * 0.4, 0.85); poe("cones_linha", W - 1.5, D * 0.4 + 0.3, 0.85)
        poe("tesoura_grande", W * 0.5 + 0.2, D - 1.3, 1.0)
        poe("engradado_madeira", W - 0.6, D - 0.6); poe("engradado_madeira", W - 0.6, D - 0.6, 0.3)
        poe("cesto_quadrado", 0.6, D * 0.6); poe("cesto_quadrado", 0.6, D * 0.6 + 0.7)
    elif tipo == "LojaRoupas":
        for k_, s_ in enumerate((W * 0.25, W * 0.5, W * 0.75)):
            poe(["arara1", "arara2", "arara3"][k_], s_, D * 0.45)
        poe("espelho", 0.25, D * 0.25, 0.0, -math.pi / 2)
        poe("busto", 1.0, 0.9, 0.0); poe("busto", W - 1.0, 0.9, 0.0, 0.4)          # na vitrine
        poe("expositor_chinelos", W - 0.1, D * 0.3, 0.0, math.pi / 2)
        poe("cabideiro_parede", W - 0.06, D * 0.65, 1.6, math.pi / 2)
        poe("provador", W - 0.7, D - 0.6, 0.0); poe("provador", W - 1.8, D - 0.6, 0.0)
        mesa(W * 0.35, D - 1.0, 1.6, 0.8, 0.8); poe("pilhas_roupas", W * 0.35 - 0.4, D - 1.0, 0.8); poe("pilhas_roupas", W * 0.35 + 0.4, D - 1.0, 0.8)
        caixa("Balcao_base", 1.6, D * 0.75, 1.8, 0.6, 1.0, "porta"); poe("caixa_registradora", 1.6, D * 0.75, 1.0)
    elif tipo == "Lanchonete":
        caixa("Balcao_base", W * 0.5, D - 1.3, min(W - 1.0, 5.0), 0.7, 1.05, "porta")
        poe("filtro_barro", W * 0.5 + 1.2, D - 1.3, 1.05); poe("caixa_registradora", W * 0.5 - 1.2, D - 1.3, 1.05)
        for s_ in [W * 0.5 + k * 0.8 for k in (-2, -1, 0, 1, 2)]:
            if 0.4 < s_ < W - 0.4: poe("banco_madeira1", s_, D - 2.0)
        poe("quadro_negro", W * 0.5, D - 0.08, 1.5)
        for s_ in (W * 0.25, W * 0.75):
            mesa(s_, D * 0.35)
            for ds in (-0.6, 0.6): poe("banco_madeira2", s_ + ds, D * 0.35)
        poe("engradado_plastico", 0.5, D - 0.5); poe("engradado_plastico", 0.5, D - 0.5, 0.3); poe("engradado_plastico", 1.1, D - 0.5)
    elif tipo == "Oficina":
        for s_ in (W * 0.3, W * 0.7):
            caixa("Bancada_tampo", s_, D - 0.6, 2.4, 0.8, 0.06, "porta", 0.86); caixa("Bancada_base", s_, D - 0.6, 2.3, 0.7, 0.86, "metal")
            poe("painel_perfurado", s_, D - 0.04, 1.2, math.pi / 2)
            poe("tesoura_grande", s_ - 0.4, D - 0.6, 0.92); poe("cones_linha", s_ + 0.4, D - 0.6, 0.92)
        for d_ in (D * 0.25, D * 0.5):
            caixa("Armario", 0.3, d_, 1.0, 0.55, 2.0, "metal")
        poe("varetas_bambu", W - 0.4, D * 0.3); poe("varetas_bambu", W - 0.6, D * 0.35)
        poe("quadro_avisos", W - 0.03, D * 0.6, 1.3, math.pi / 2)
        for k in range(3): poe("engradado_madeira", W - 0.7, 0.8 + k * 0.95)
        mesa(W * 0.5, D * 0.35, 2.0, 1.0, 0.85); poe("banco_madeira1", W * 0.5 - 0.6, D * 0.35 - 0.8); poe("banco_madeira1", W * 0.5 + 0.6, D * 0.35 - 0.8)
    elif tipo == "SedeLinhaFrente":
        # salão de treino na frente; salas reservadas no fundo (parede com porta)
        dp = D * 0.62
        caixa("Tatame", W * 0.5, dp * 0.5 + 0.3, W * 0.7, dp * 0.6, 0.04, "tatame")
        poe("quadro_negro", W * 0.5, dp - 0.15, 1.3)
        poe("quadro_avisos", 0.05, dp * 0.5, 1.3, -math.pi / 2)
        for k in range(3): poe("banco_madeira2", W - 0.4, 1.0 + k * 0.9)
        for k in range(2): poe("engradado_plastico", 0.5 + k * 0.6, 0.7)
        # parede divisória (0,15 m) com porta de 1,0 m e duas salas
        x, y = p(0, dp); mm = Malha()
        segs = [(0, W * 0.25 - 0.5), (W * 0.25 + 0.5, W * 0.75 - 0.5), (W * 0.75 + 0.5, W)]
        for a, b in segs:
            (xa, ya), (xb, yb) = p(a, dp), p(b, dp + 0.15)
            mm.box(min(xa, xb), max(xa, xb), min(ya, yb), max(ya, yb), 0, H_TERREO, 0)
        (xa, ya), (xb, yb) = p(W * 0.5 - 0.075, dp), p(W * 0.5 + 0.075, D)
        mm.box(min(xa, xb), max(xa, xb), min(ya, yb), max(ya, yb), 0, H_TERREO, 0)
        mm.objeto("Divisorias", [pm], ci, pai=e)
        for s_ in (W * 0.25, W * 0.75):
            mesa(s_, dp + (D - dp) * 0.55, 1.4, 0.8)
            poe("banco_madeira1", s_ - 0.4, dp + (D - dp) * 0.55 - 0.7); poe("banco_madeira1", s_ + 0.4, dp + (D - dp) * 0.55 - 0.7)
    print("interior", tipo, "frente", F, "W×D", round(W, 1), round(D, 1))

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

# ---------------------------------------------------------------- terraços acessíveis por escada de laje
# Medidas da escada de laje de referência (escadas_laje_plano.json / Escada_1461): largura 0,9; piso 0,27; espelho 0,1875;
# 16 espelhos por lance (3,0 m); patamar de 0,9 m na virada; patamar de chegada 0,43 m. Terraço a 3,0 m (1 lance) ou 6,0 m (2 lances).
ESP, PISO, LARG = 0.1875, 0.27, 0.9
TERRACOS = []

def rot_local(x, y, rz):
    c, s = math.cos(rz), math.sin(rz); return (x * c - y * s, x * s + y * c)

def terraco(n, cx, cy, rz, TW, TD, Ht, colecao):
    """Anexo de um ou dois pavimentos com terraço na laje. Quadro local: escada no lado S (-Y)."""
    X0, X1, Y0, Y1 = -TW / 2, TW / 2, -TD / 2, TD / 2
    e = empty(f"Terraco_{n:02d}", (cx, cy, ALT_CALCADA), colecao); e.rotation_euler = (0, 0, rz)
    cor = M[random.choice([k for k in M if k.startswith("parede")])]
    m = Malha(); m.box(X0, X1, Y0, Y1, 0, Ht, 0, topo=False); m.quad_z(X0, X1, Y0, Y1, Ht + 0.001, 1)
    esc = Malha(); cor_ = Malha(); segs = []
    def degrau(xa, xb, ya, yb, z): esc.box(xa, xb, ya, yb, 0, z, 0)
    def corrimao_x(xa, xb, y, z0, z1):            # corrimão inclinado ao longo de x (de z0 a z1)
        nposte = max(2, int(abs(xb - xa) / 1.0) + 1)
        for i in range(nposte):
            t = i / (nposte - 1); x = xa + (xb - xa) * t; z = z0 + (z1 - z0) * t
            cor_.box(x - 0.02, x + 0.02, y - 0.02, y + 0.02, z, z + 0.9, 0)
        cor_.quad((xa, y - 0.025, z0 + 0.9), (xb, y - 0.025, z1 + 0.9), (xb, y + 0.025, z1 + 0.95), (xa, y + 0.025, z0 + 0.95), 0)
        cor_.quad((xa, y + 0.025, z0 + 0.95), (xb, y + 0.025, z1 + 0.95), (xb, y - 0.025, z1 + 0.9), (xa, y - 0.025, z0 + 0.9), 0)
    def corrimao_y(ya, yb, x, z0, z1):
        nposte = max(2, int(abs(yb - ya) / 1.0) + 1)
        for i in range(nposte):
            t = i / (nposte - 1); y = ya + (yb - ya) * t; z = z0 + (z1 - z0) * t
            cor_.box(x - 0.02, x + 0.02, y - 0.02, y + 0.02, z, z + 0.9, 0)
        cor_.quad((x + 0.025, ya, z0 + 0.9), (x + 0.025, yb, z1 + 0.9), (x - 0.025, yb, z1 + 0.95), (x - 0.025, ya, z0 + 0.95), 0)
        cor_.quad((x - 0.025, ya, z0 + 0.95), (x - 0.025, yb, z1 + 0.95), (x + 0.025, yb, z1 + 0.9), (x + 0.025, ya, z0 + 0.9), 0)
    if Ht <= 3.01:
        # um lance perpendicular à parede S, chegando num patamar de 0,43 m colado à laje
        ux = X0 + 1.4; xa, xb = ux - LARG / 2, ux + LARG / 2
        esc.box(xa, xb, Y0 - 0.43, Y0, 0, Ht, 0)                                       # patamar de chegada
        for k in range(1, 16):
            ya = Y0 - 0.43 - (16 - k) * PISO; degrau(xa, xb, ya, ya + PISO, k * ESP)
        y_ini = Y0 - 0.43 - 15 * PISO
        for x in (xa, xb): corrimao_y(y_ini, Y0 - 0.43, x, ESP, Ht)
        gap = ("S", ux)
        segs.append(dict(lance=True, a=(ux, y_ini, 0.0), dir=(0, 1), degraus=16, comp=round(15 * PISO, 4)))
        segs.append(dict(lance=False, a=(ux, Y0 - 0.43, Ht), dir=(0, 1), degraus=0, comp=0.43))
        area = (min(X0, xa) - 0.3, max(X1, xb), y_ini - 1.5, Y1)
    else:
        # lance 1 ao longo da parede S (+X) até um patamar na quina; vira 90° e sobe pela parede L (+Y)
        x_ini = X1 - 15 * PISO
        for k in range(1, 16): degrau(x_ini + (k - 1) * PISO, x_ini + k * PISO, Y0 - LARG, Y0, k * ESP)
        esc.box(X1, X1 + LARG, Y0 - LARG, Y0, 0, 3.0, 0)                                 # patamar da virada (0,9 × 0,9)
        for k in range(17, 32): degrau(X1, X1 + LARG, Y0 + (k - 17) * PISO, Y0 + (k - 16) * PISO, k * ESP)
        y_top = Y0 + 15 * PISO
        esc.box(X1, X1 + LARG, y_top, y_top + LARG, 0, Ht, 0)                            # patamar de chegada
        corrimao_x(x_ini, X1, Y0 - LARG, ESP, 3.0); corrimao_x(X1, X1 + LARG, Y0 - LARG, 3.0, 3.0)
        corrimao_y(Y0 - LARG, Y0, X1 + LARG, 3.0, 3.0); corrimao_y(Y0, y_top, X1 + LARG, 3.0 + ESP, Ht); corrimao_y(y_top, y_top + LARG, X1 + LARG, Ht, Ht)
        gap = ("L", y_top + LARG / 2)
        segs += [dict(lance=True, a=(x_ini, Y0 - LARG / 2, 0.0), dir=(1, 0), degraus=16, comp=round(15 * PISO, 4)),
                 dict(lance=False, a=(X1, Y0 - LARG / 2, 3.0), dir=(1, 0), degraus=0, comp=LARG),
                 dict(lance=True, a=(X1 + LARG / 2, Y0, 3.0), dir=(0, 1), degraus=16, comp=round(15 * PISO, 4)),
                 dict(lance=False, a=(X1 + LARG / 2, y_top, Ht), dir=(0, 1), degraus=0, comp=LARG)]
        area = (x_ini - 0.3, X1 + LARG + 1.5, Y0 - LARG - 1.5, Y1)
    # mureta com vão de 0,9 m na chegada da escada
    for lado in "SNOL":
        if lado in "SN":
            ya, yb = (Y0, Y0 + 0.2) if lado == "S" else (Y1 - 0.2, Y1); pecas = [(X0, X1)]
        else:
            xa_, xb_ = (X0, X0 + 0.2) if lado == "O" else (X1 - 0.2, X1); pecas = [(Y0 + 0.2, Y1 - 0.2)]
        if gap[0] == lado:
            a, b = pecas[0]; pecas = [(a, gap[1] - LARG / 2), (gap[1] + LARG / 2, b)]
        for a, b in pecas:
            if b - a < 0.05: continue
            if lado in "SN": m.box(a, b, ya, yb, Ht, Ht + 1.0, 0)
            else: m.box(xa_, xb_, a, b, Ht, Ht + 1.0, 0)
    # porta de depósito no lado N (térreo)
    if ref_mesh("AbGLB_porta_loja"): instancia("Porta", ref_mesh("AbGLB_porta_loja"), colecao, (0.0, Y1 + 0.06, 0.0), ROT["N"], 1.0, e)
    m.objeto("Corpo", [cor, M["laje"]], colecao, pai=e)
    esc.objeto("EscadaLaje", [M["degrau"]], colecao, pai=e)
    cor_.objeto("Corrimao", [M["metal"]], colecao, pai=e)
    # banco e vasos no terraço (ponto de soltar pipa)
    if bpy.data.meshes.get("Movel_banco_madeira2"): instancia("Banco", bpy.data.meshes["Movel_banco_madeira2"], colecao, (X0 + 1.0, Y1 - 1.0, Ht), 0.0, 1.0, e)
    pl = ref_mesh("PlantaGLB_dypsis")
    if pl: instancia("Vaso", pl, colecao, (X1 - 0.8, Y1 - 0.8, Ht), 0.0, 1.0, e)
    p = bpy.data.objects.new(f"PontoPipa_Terraco_{n:02d}", None); p.empty_display_type = 'CONE'; p.empty_display_size = 1.0
    colecao.objects.link(p); p.parent = e; p.location = (0.0, 0.0, Ht + 0.01)
    # dados da escada em coordenadas do mundo (como escadas_laje_plano.json)
    wseg = []
    for s in segs:
        ax, ay = rot_local(s["a"][0], s["a"][1], rz); dx, dy = rot_local(s["dir"][0], s["dir"][1], rz)
        wseg.append(dict(lance=s["lance"], ax=round(cx + ax, 4), ay=round(cy + ay, 4), az=round(ALT_CALCADA + s["a"][2], 4), dx=round(dx, 4), dy=round(dy, 4),
                         degraus=s["degraus"], espelho=ESP if s["lance"] else 0.0, comp=s["comp"], largura=LARG, piso=PISO))
    e["escada_laje"] = json.dumps(dict(base=ALT_CALCADA, topo=round(ALT_CALCADA + Ht, 4), largura=LARG, piso=PISO, espelho=ESP, segmentos=wseg))
    e["planta"] = json.dumps(dict(x0=cx - TW / 2, x1=cx + TW / 2, y0=cy - TD / 2, y1=cy + TD / 2, altura=Ht, terraco=True, rz=rz))
    TERRACOS.append(dict(nome=e.name, x=cx, y=cy, topo=ALT_CALCADA + Ht))
    return area

def etapa_terracos():
    """Até 8 terraços (metade a 3 m, metade a 6 m) nos miolos de quadra com espaço livre; giro em múltiplos de 90°."""
    c = col("Terracos", col("Centro")); n = 0
    alvo = 8; tent = 0
    while n < alvo and tent < 4000:
        tent += 1
        q = random.choice(QUADRAS)
        TW, TD = random.uniform(7.0, 10.0), random.uniform(6.0, 8.0)
        Ht = 3.0 if n % 2 == 0 else 6.0
        rz = random.choice([0.0, math.pi / 2, math.pi, -math.pi / 2])
        cx = random.uniform(q["x0"] + 8, q["x1"] - 8); cy = random.uniform(q["y0"] + 8, q["y1"] - 8)
        # caixa ocupada (corpo + escada + 1,5 m livre na saída) no mundo
        X0, X1, Y0, Y1 = -TW / 2, TW / 2, -TD / 2, TD / 2
        loc = (X0 - 0.3 + 1.4 - 1.0, X1, Y0 - 0.43 - 15 * PISO - 1.5, Y1) if Ht <= 3.01 else (X1 - 15 * PISO - 0.3, X1 + LARG + 1.5, Y0 - LARG - 1.5, Y1)
        loc = (min(loc[0], X0), loc[1], loc[2], loc[3])
        pts = [rot_local(x, y, rz) for x in (loc[0], loc[1]) for y in (loc[2], loc[3])]
        wx0, wx1 = cx + min(p[0] for p in pts), cx + max(p[0] for p in pts); wy0, wy1 = cy + min(p[1] for p in pts), cy + max(p[1] for p in pts)
        if not (cheio(livre, wx0 - 0.5, wx1 + 0.5, wy0 - 0.5, wy1 + 0.5) and vazio(ocup, wx0 - 1.0, wx1 + 1.0, wy0 - 1.0, wy1 + 1.0)): continue
        if any(abs(t["x"] - cx) < 40 and abs(t["y"] - cy) < 40 for t in TERRACOS): continue      # espalhados pelo Centro
        n += 1
        terraco(n, cx, cy, rz, TW, TD, Ht, c)
        marca(ocup, wx0, wx1, wy0, wy1)
    print("terraços:", n, [(t["nome"], round(t["x"], 1), round(t["y"], 1), round(t["topo"], 2)) for t in TERRACOS])

# ---------------------------------------------------------------- vento, pontos de pipa e rotas (marcados pela geometria)
# Vento global do jogo (Vento.cs): 7 m/s a 20 m, direcao 20° (0 = para −Z da Unity = −Y do Blender), rajadas 0,25.
VENTO_DIR_GRAUS = 20.0
VD = (-math.sin(math.radians(VENTO_DIR_GRAUS)), -math.cos(math.radians(VENTO_DIR_GRAUS)))   # para onde sopra (Blender XY)
VENTO = []; PONTOS_PIPA = []; ROTAS = []

def predios_info():
    out = []
    for e in bpy.data.objects:
        if e.type == 'EMPTY' and "planta" in e.keys() and e.name.startswith(("Predio_", "Torre_", "Terraco_")):
            p = json.loads(e["planta"]); out.append(dict(nome=e.name, x0=p["x0"], x1=p["x1"], y0=p["y0"], y1=p["y1"], h=p["altura"] + ALT_CALCADA))
    return out

def caixa_vento(nome, tipo, fator, cx, cy, sx, sy, h, colecao, rz=0.0, obs=""):
    """Volume de vento: caixa em arame (não renderiza), com props para o jogo."""
    m = Malha(); m.box(-sx / 2, sx / 2, -sy / 2, sy / 2, 0, h, 0, fundo=True)
    ob = m.objeto(nome, [M["vento_" + tipo]], colecao)
    ob.location = (cx, cy, ALT_CALCADA); ob.rotation_euler = (0, 0, rz)
    ob.display_type = 'WIRE'; ob.hide_render = True
    ob["vento"] = json.dumps(dict(tipo=tipo, fator=fator, obs=obs))
    VENTO.append(dict(nome=nome, tipo=tipo, fator=fator, centro=[round(cx, 2), round(cy, 2), round(ALT_CALCADA + h / 2, 2)],
                      tamanho=[round(sx, 2), round(sy, 2), round(h, 2)], giro_z_graus=round(math.degrees(rz), 1), obs=obs))
    return ob

def etapa_vento():
    c = col("Vento", col("Centro"))
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    VENTO.clear(); PONTOS_PIPA.clear()
    P_ = predios_info()
    ang_v = math.atan2(VD[1], VD[0])
    # 1) abrigos: a sotavento de cada prédio com h ≥ 12 m, comprimento 2·h (máx. 70 m), largura do prédio perpendicular ao vento
    for p in P_:
        if p["h"] < 12: continue
        w = abs((p["x1"] - p["x0"]) * VD[1]) + abs((p["y1"] - p["y0"]) * VD[0])           # largura projetada ⟂ vento
        L = min(2.0 * p["h"], 70.0)
        cx = (p["x0"] + p["x1"]) / 2; cy = (p["y0"] + p["y1"]) / 2
        r = 0.5 * (abs((p["x1"] - p["x0"]) * VD[0]) + abs((p["y1"] - p["y0"]) * VD[1]))  # meia profundidade ao longo do vento
        d = r + L / 2
        caixa_vento(f"Vento_Abrigo_{p['nome']}", "abrigo", round(max(0.3, 1.0 - 0.012 * p["h"]), 2), cx + VD[0] * d, cy + VD[1] * d, L, w, p["h"] * 0.8, c,
                    ang_v, "esteira do prédio: vento fraco e virando")
    # 2) corredores: ruas com eixo a ≤ 35° do vento, ladeadas por prédios com altura média ≥ 15 m
    for r in RUAS:
        eixo = (0.0, 1.0) if r["eixo"] == "v" else (1.0, 0.0)
        cosang = abs(eixo[0] * VD[0] + eixo[1] * VD[1])
        larg = (r["x1"] - r["x0"]) if r["eixo"] == "v" else (r["y1"] - r["y0"])
        comp = (r["y1"] - r["y0"]) if r["eixo"] == "v" else (r["x1"] - r["x0"])
        viz = [p for p in P_ if (r["eixo"] == "v" and min(abs(p["x1"] - r["x0"]), abs(p["x0"] - r["x1"])) < CALCADA + 1 and p["y1"] > r["y0"] and p["y0"] < r["y1"]) or
               (r["eixo"] == "h" and min(abs(p["y1"] - r["y0"]), abs(p["y0"] - r["y1"])) < CALCADA + 1 and p["x1"] > r["x0"] and p["x0"] < r["x1"])]
        if not viz: continue
        hm = sum(p["h"] for p in viz) / len(viz)
        if cosang >= math.cos(math.radians(35)) and hm >= 15:
            fator = round(min(1.5, 1.0 + 0.15 * hm / (larg + 2 * CALCADA)), 2)
            cx, cy = (r["x0"] + r["x1"]) / 2, (r["y0"] + r["y1"]) / 2
            sx, sy = (larg + 2 * CALCADA, comp) if r["eixo"] == "v" else (comp, larg + 2 * CALCADA)
            caixa_vento(f"Vento_Corredor_{r['nome']}", "corredor", fator, cx, cy, sx, sy, hm, c, 0.0, f"rua alinhada ao vento, H/W = {hm / (larg + 2 * CALCADA):.1f}")
        elif cosang < math.cos(math.radians(55)) and hm >= 15:
            cx, cy = (r["x0"] + r["x1"]) / 2, (r["y0"] + r["y1"]) / 2
            sx, sy = (larg + 2 * CALCADA, comp) if r["eixo"] == "v" else (comp, larg + 2 * CALCADA)
            caixa_vento(f"Vento_RuaTransversal_{r['nome']}", "abrigo", 0.6, cx, cy, sx, sy, hm * 0.7, c, 0.0, "rua cruzando o vento entre prédios altos: vento passa por cima")
    # 3) esquinas a barlavento das torres (h ≥ 40 m): aceleração nas duas quinas laterais
    for p in P_:
        if p["h"] < 40: continue
        cx = (p["x0"] + p["x1"]) / 2; cy = (p["y0"] + p["y1"]) / 2
        cantos = [(p["x0"], p["y0"]), (p["x0"], p["y1"]), (p["x1"], p["y0"]), (p["x1"], p["y1"])]
        # quinas laterais = as duas com menor |projeção no vento| relativa
        cantos.sort(key=lambda q: abs((q[0] - cx) * VD[0] + (q[1] - cy) * VD[1]))
        for i, (qx, qy) in enumerate(cantos[:2]):
            ox, oy = (qx - cx), (qy - cy); n_ = math.hypot(ox, oy) or 1
            caixa_vento(f"Vento_Esquina_{p['nome']}_{i + 1}", "esquina", 1.4, qx + ox / n_ * 4, qy + oy / n_ * 4, 8, 8, min(p["h"], 30), c, 0.0, "quina de torre: rajada forte e mudança de direção")
    print("volumes de vento:", len(VENTO), {t: sum(1 for v in VENTO if v["tipo"] == t) for t in ("corredor", "abrigo", "esquina")})
    etapa_pontos_pipa(P_)

def dentro_abrigo(x, y):
    for v in VENTO:
        if v["tipo"] != "abrigo": continue
        cx, cy = v["centro"][0], v["centro"][1]; a = math.radians(v["giro_z_graus"])
        lx = (x - cx) * math.cos(a) + (y - cy) * math.sin(a); ly = -(x - cx) * math.sin(a) + (y - cy) * math.cos(a)
        if abs(lx) <= v["tamanho"][0] / 2 and abs(ly) <= v["tamanho"][1] / 2: return True
    return False

def etapa_pontos_pipa(P_):
    """Pontos de soltar pipa: terraços + espaços abertos no chão (≥ 10 m de prédio, fora de abrigo, céu livre a barlavento)."""
    c = col("PontosPipa", col("Centro"))
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    if not TERRACOS:
        for e in bpy.data.objects:
            if e.name.startswith("Terraco_") and e.type == 'EMPTY' and "planta" in e.keys():
                pl = json.loads(e["planta"]); TERRACOS.append(dict(nome=e.name, x=e.location.x, y=e.location.y, topo=ALT_CALCADA + pl["altura"]))
    for t in TERRACOS:
        PONTOS_PIPA.append(dict(nome="PontoPipa_" + t["nome"], x=round(t["x"], 2), y=round(t["y"], 2), z=round(t["topo"], 2), tipo="terraço"))
    cands = []
    for _ in range(6000):
        x = random.uniform(LIM["x0"] + 6, LIM["x1"] - 6); y = random.uniform(LIM["y0"] + 6, LIM["y1"] - 6)
        if not vazio(rua_mask, x - 2, x + 2, y - 2, y + 2) and not any(k["x0"] <= x <= k["x1"] and k["y0"] <= y <= k["y1"] for k in CANT): continue
        if dentro_abrigo(x, y): continue
        dmin = min((max(p["x0"] - x, 0, x - p["x1"]) ** 2 + max(p["y0"] - y, 0, y - p["y1"]) ** 2) ** 0.5 for p in P_)
        if dmin < 8: continue
        # céu livre a barlavento: nenhum prédio com h > 10 m nos 30 m de onde o vento vem
        bloqueado = False
        for s_ in range(5, 26, 5):
            ux, uy = x - VD[0] * s_, y - VD[1] * s_
            if any(p["x0"] <= ux <= p["x1"] and p["y0"] <= uy <= p["y1"] and p["h"] > 12 for p in P_): bloqueado = True; break
        if bloqueado: continue
        cands.append((dmin, x, y))
    cands.sort(reverse=True); escolhidos = []
    for dmin, x, y in cands:
        if all(math.hypot(x - a, y - b) > 30 for a, b in escolhidos) and all(math.hypot(x - t["x"], y - t["y"]) > 20 for t in TERRACOS): escolhidos.append((x, y))
        if len(escolhidos) >= 10: break
    for i, (x, y) in enumerate(escolhidos):
        PONTOS_PIPA.append(dict(nome=f"PontoPipa_Chao_{i + 1:02d}", x=round(x, 2), y=round(y, 2), z=ALT_CALCADA, tipo="chão aberto"))
    for p in PONTOS_PIPA:
        if p["tipo"] == "terraço": continue
        o = bpy.data.objects.new(p["nome"], None); o.empty_display_type = 'CONE'; o.empty_display_size = 1.5
        o.location = (p["x"], p["y"], p["z"]); c.objects.link(o)
    print("pontos de pipa:", len(PONTOS_PIPA), "(terraços", len(TERRACOS), ")")

def etapa_rotas():
    """Rota direta cronometrável (norte–sul pela calçada oeste da avenida) + direta leste–oeste + 2 alternativas."""
    c = col("Rotas", col("Centro"))
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    ROTAS.clear()
    xa = AV_X0 - 1.6                                         # calçada oeste da avenida
    ybul = (CANT[1]["y0"] + CANT[1]["y1"]) / 2
    def rua(n): return [r for r in RUAS if r["nome"] == n][0]
    so_v1, no_v1 = rua("SO_v1"), rua("NO_v1")
    rotas = {
        "Rota_direta_NS": [(xa, LIM["y0"] + 1), (xa, LIM["y1"] - 1)],
        "Rota_direta_LO": [(LIM["x0"] + 1, ybul), (LIM["x1"] - 1, ybul)],
        "Rota_alternativa_ruas_oeste": [(xa, LIM["y0"] + 1), (xa, rua("SO_h5")["y1"] + 1.6), ((so_v1["x0"] + so_v1["x1"]) / 2 + 3, rua("SO_h5")["y1"] + 1.6),
                                        ((so_v1["x0"] + so_v1["x1"]) / 2 + 3, ybul), ((no_v1["x0"] + no_v1["x1"]) / 2 + 3, ybul), ((no_v1["x0"] + no_v1["x1"]) / 2 + 3, LIM["y1"] - 1)],
        "Rota_alternativa_leste": [(-xa, LIM["y0"] + 1), (-xa, ybul), (LIM["x1"] - 12, ybul), (LIM["x1"] - 12, LIM["y1"] - 1)],
    }
    for nome, pts in rotas.items():
        cu = bpy.data.curves.new(nome, 'CURVE'); cu.dimensions = '3D'; sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
        for i, (x, y) in enumerate(pts): sp.points[i].co = (x, y, ALT_CALCADA + 0.3, 1)
        cu.bevel_depth = 0.25
        ob = bpy.data.objects.new(nome, cu); c.objects.link(ob); ob.hide_render = True
        ob.data.materials.append(M["rota"])
        L = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts[:-1], pts[1:]))
        ROTAS.append(dict(nome=nome, comprimento_m=round(L, 1), tempo_correndo_s=round(L / 5.2, 1), tempo_andando_s=round(L / 2.0, 1), pontos=[[round(x, 2), round(y, 2)] for x, y in pts]))
    print("rotas:", [(r["nome"], r["comprimento_m"], r["tempo_correndo_s"]) for r in ROTAS])

def etapa_dados():
    """Grava tools/centro/centro_dados.json (Blender: X leste, Y norte, Z cima; Unity = (x, z, y))."""
    bpy.context.view_layer.update()            # matrix_world dos filhos recém-criados só vale depois do update
    P_ = predios_info()
    esc_m = []; esc_l = []; ints = []
    for o in bpy.data.objects:
        if "escada_mao" in o.keys() and o.parent:
            d = json.loads(o["escada_mao"]); w = o.matrix_world.translation; d.update(pai=o.parent.name, x=round(w.x, 3), y=round(w.y, 3), giro_z_graus=round(math.degrees(o.matrix_world.to_euler().z), 1)); esc_m.append(d)
        if "escada_laje" in o.keys():
            d = json.loads(o["escada_laje"]); d.update(terraco=o.name); esc_l.append(d)
        if "interior" in o.keys():
            p = json.loads(o["planta"]); ints.append(dict(tipo=o["interior"], predio=o.name, **{k: round(v, 2) for k, v in p.items() if k in ("x0", "x1", "y0", "y1")}))
    dados = dict(
        escala="1 unidade = 1 m; Blender X leste, Y norte, Z cima; Unity = (x, z, y)",
        limites=LIM, calcada=dict(largura=CALCADA, altura=ALT_CALCADA),
        jogador=dict(andar=2.0, correr=5.2, altura=1.84, raio=0.32, degrau_max=0.2, rampa_max_graus=50),
        vento_global=dict(velocidade_20m=7.0, direcao_graus=VENTO_DIR_GRAUS, rajadas=0.25, vetor_blender=[round(VD[0], 3), round(VD[1], 3)]),
        ruas=RUAS, canteiros=CANT, predios=[dict(nome=p["nome"], x0=round(p["x0"], 2), x1=round(p["x1"], 2), y0=round(p["y0"], 2), y1=round(p["y1"], 2), altura=round(p["h"], 2)) for p in P_],
        escadas_mao=esc_m, escadas_laje=esc_l, interiores=ints, vento=VENTO, pontos_pipa=PONTOS_PIPA, rotas=ROTAS)
    json.dump(dados, open(os.path.join(PASTA, "centro_dados.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("dados:", len(P_), "construções,", len(esc_m), "escadas de agarrar,", len(esc_l), "escadas de laje,", len(ints), "interiores")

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
    print("prédios comuns:", n, "torres:", len(TORRES), "escadas de agarrar:", len([o for o in bpy.data.objects if o.name.startswith("EscadaMao") and o.parent]), "sem lugar p/ escada:", ESC_FALHAS, "interiores:", INT_FEITOS)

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
    INT_FEITOS.clear(); ESC_FALHAS.clear(); TERRACOS.clear(); ESC_MAO.clear(); ARV_N[0] = 0; PRED_N[0] = 0; ocup[:] = False; ARV_MASK[:] = False
    print("limpo:", len(obs))

mats()
for et in ETAPAS:
    print("== etapa", et)
    {"terracos": etapa_terracos, "vento": etapa_vento, "rotas": etapa_rotas, "dados": etapa_dados, "texturas": etapa_texturas, "ceu": etapa_ceu, "limpar": etapa_limpar, "chao": etapa_chao, "ruas": etapa_ruas, "sinalizacao": etapa_sinalizacao, "calcadas": etapa_calcadas,
     "canteiros": etapa_canteiros, "quadras": etapa_quadras, "postes": etapa_postes, "arvores": etapa_arvores}[et]()
bpy.context.view_layer.update()
print("objetos:", len(bpy.data.objects))
