# Biblioteca da Praça do Vento (roda DENTRO do Blender, fila tools/praca_vento/fila).
# Base copiada de tools/parque/gerar_parque.py (05/10, Parque Solto): util 2D, Malha, materiais, banco, poste, palmeira 3D, instâncias.
# Acréscimos: UV por mundo (texturas repetíveis), materiais com imagem, paredes com vãos, telhados.
import bpy, bmesh, math, random, json, os
from mathutils import Vector, Matrix
rng = random.Random(11)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PRACA = os.path.join(RAIZ, "cenarios", "Mapa Relo City", "Praça do vento")
GER = os.path.join(PRACA, "gerado"); TEX = os.path.join(GER, "texturas")
REF = os.path.join(RAIZ, "cenarios", "novo_mapa", "02_correcoes_0310.blend")
# ------------------------------------------------------------------ util 2D
def chaikin(pts, n=3, fechado=True):
    for _ in range(n):
        novo = []
        m = len(pts)
        rng_ = range(m) if fechado else range(m - 1)
        for i in rng_:
            p, q = Vector(pts[i]), Vector(pts[(i + 1) % m])
            novo += [p * 0.75 + q * 0.25, p * 0.25 + q * 0.75]
        if not fechado:
            novo = [Vector(pts[0])] + novo + [Vector(pts[-1])]
        pts = novo
    return [Vector(p) for p in pts]

def catmull(pts, seg=8, fechado=False):
    P = [Vector(p) for p in pts]
    out = []
    m = len(P)
    rngi = range(m) if fechado else range(m - 1)
    for i in rngi:
        p0 = P[(i - 1) % m] if fechado else P[max(i - 1, 0)]
        p1, p2 = P[i], P[(i + 1) % m]
        p3 = P[(i + 2) % m] if fechado else P[min(i + 2, m - 1)]
        for k in range(seg):
            t = k / seg
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    if not fechado:
        out.append(P[-1])
    return out

def offset_poly(pts, dist):
    """desloca polígono fechado (anti-horário) para fora por dist (bissetriz)."""
    m = len(pts); out = []
    for i in range(m):
        p0, p1, p2 = pts[i - 1], pts[i], pts[(i + 1) % m]
        e0 = (p1 - p0).normalized(); e1 = (p2 - p1).normalized()
        n0 = Vector((e0.y, -e0.x)); n1 = Vector((e1.y, -e1.x))
        b = (n0 + n1)
        if b.length < 1e-6:
            b = n1
        b.normalize()
        c = max(0.5, b.dot(n1))
        out.append(p1 + b * (dist / c))
    return out

def area(pts):
    return 0.5 * sum(pts[i].x * pts[(i + 1) % len(pts)].y - pts[(i + 1) % len(pts)].x * pts[i].y for i in range(len(pts)))

def anti_horario(pts):
    return pts if area(pts) > 0 else pts[::-1]

def dentro(p, poly):
    x, y = p.x, p.y; ok = False; m = len(poly)
    for i in range(m):
        a, b = poly[i], poly[(i + 1) % m]
        if (a.y > y) != (b.y > y):
            xi = a.x + (y - a.y) * (b.x - a.x) / (b.y - a.y)
            if xi > x: ok = not ok
    return ok

def dist_poly(p, poly):
    best = 1e9; m = len(poly)
    for i in range(m):
        a, b = poly[i], poly[(i + 1) % m]
        ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
        best = min(best, (a + ab * t - p).length)
    return best

def dist_polilinha(p, pts):
    best = 1e9
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]
        ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
        best = min(best, (a + ab * t - p).length)
    return best

def clip_rect(poly, x0, x1, y0, y1):
    def clip(pts, inside, inter):
        out = []
        for i in range(len(pts)):
            cur, prev = pts[i], pts[i - 1]
            if inside(cur):
                if not inside(prev): out.append(inter(prev, cur))
                out.append(cur)
            elif inside(prev):
                out.append(inter(prev, cur))
        return out
    def ix(a, b, x):
        t = (x - a.x) / (b.x - a.x); return Vector((x, a.y + (b.y - a.y) * t))
    def iy(a, b, y):
        t = (y - a.y) / (b.y - a.y); return Vector((a.x + (b.x - a.x) * t, y))
    poly = clip(poly, lambda p: p.x >= x0, lambda a, b: ix(a, b, x0))
    poly = clip(poly, lambda p: p.x <= x1, lambda a, b: ix(a, b, x1))
    poly = clip(poly, lambda p: p.y >= y0, lambda a, b: iy(a, b, y0))
    poly = clip(poly, lambda p: p.y <= y1, lambda a, b: iy(a, b, y1))
    return poly

def clip_meio_plano(poly, p0, nrm):
    """mantém o lado nrm·(p-p0) >= 0"""
    out = []
    f = lambda p: (p - p0).dot(nrm)
    for i in range(len(poly)):
        cur, prev = poly[i], poly[i - 1]
        fc, fp = f(cur), f(prev)
        if fc >= 0:
            if fp < 0:
                t = fp / (fp - fc); out.append(prev + (cur - prev) * t)
            out.append(cur)
        elif fp >= 0:
            t = fp / (fp - fc); out.append(prev + (cur - prev) * t)
    return out

def rect_arred(x0, x1, y0, y1, r, n=10):
    pts = []
    cantos = [((x1 - r, y1 - r), 0), ((x0 + r, y1 - r), 90), ((x0 + r, y0 + r), 180), ((x1 - r, y0 + r), 270)]
    for (cx, cy), a0 in cantos:
        for k in range(n + 1):
            a = math.radians(a0 + 90 * k / n)
            pts.append(Vector((cx + r * math.cos(a), cy + r * math.sin(a))))
    return pts

# ------------------------------------------------------------------ materiais / objetos
MATS = {}
def mat(nome, cor, rough=0.8, alpha=1.0, metal=0.0, emis=None):
    m = MATS.get(nome) or bpy.data.materials.get(nome)
    if m is None:
        m = bpy.data.materials.new(nome)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = (*cor, 1.0)
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metal
        bsdf.inputs["Alpha"].default_value = alpha
        if emis:
            bsdf.inputs["Emission Color"].default_value = (*emis, 1.0)
            bsdf.inputs["Emission Strength"].default_value = 2.0
        m.diffuse_color = (*cor, alpha)
        m.roughness = rough; m.metallic = metal
        if alpha < 1.0:
            m.surface_render_method = 'BLENDED' if hasattr(m, "surface_render_method") else None
    MATS[nome] = m
    return m

def hexc(h):
    h = h.lstrip("#"); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))

def cor_srgb(h):
    """hex sRGB -> linear"""
    return tuple((c / 12.92) if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in hexc(h))

TILE = {}          # nome do material -> tamanho da textura em m (ou caixa (x0,y0,x1,y1) para projeção única)

def mat_img(nome, arquivo, tile, rough=0.85, cor=None):
    m = MATS.get(nome) or bpy.data.materials.get(nome)
    if m is None:
        m = bpy.data.materials.new(nome); m.use_nodes = True
        nt = m.node_tree; bsdf = nt.nodes.get("Principled BSDF")
        tx = nt.nodes.new("ShaderNodeTexImage"); tx.location = (-400, 200)
        tx.image = bpy.data.images.load(os.path.join(TEX, arquivo), check_existing=True)
        nt.links.new(tx.outputs["Color"], bsdf.inputs["Base Color"])
        bsdf.inputs["Roughness"].default_value = rough
        im = tx.image; n = im.size[0] * im.size[1]
        import numpy as np
        px = np.empty(n * 4, dtype=np.float32); im.pixels.foreach_get(px)
        med = px.reshape(-1, 4)[:, :3].mean(0)
        m.diffuse_color = (*[float(c) for c in (cor or med)], 1.0); m.roughness = rough
    MATS[nome] = m; TILE[m.name] = tile
    return m

def M(nome):
    img = {
        "piso": ("Piso_intertravado", "piso_intertravado.png", 2.0), "passeio": ("Passeio_concreto", "passeio_concreto.png", 2.0),
        "calcada": ("Calcada_rua", "calcada_rua.png", 2.0), "asfalto": ("Asfalto", "asfalto.png", 4.0),
        "grama": ("Grama_canteiro", "grama_canteiro.png", 3.0), "skate": ("Concreto_skate", "concreto_skate.png", 6.0),
        "telha": ("Telha_ceramica", "telha.png", 1.2), "terra": ("Terra_canteiro", "terra.png", 1.5),
    }
    if nome in img:
        n, a, t = img[nome]; return mat_img(n, a, t)
    if nome == "campao":
        box = json.load(open(os.path.join(TEX, "campao_box.json")))["campao_box"]
        return mat_img("Campao_grama_terra", "campao.png", tuple(box), rough=0.95)
    tabela = {
        "faixa": ("Faixa_branca", "#ecebe6"), "faixa_amarela": ("Faixa_amarela", "#e9c13a"), "meiofio": ("Meio_fio", "#bdb6aa"),
        "guia_amarela": ("Guia_amarela", "#e6c229"), "guia_escura": ("Guia_grafite", "#4a4a4a"),
        "madeira": ("Madeira_escura", "#8a5a32"), "madeira2": ("Madeira_clara", "#c8955e"), "metal": ("Metal_preto", "#2a2a2c"),
        "metal_cinza": ("Metal_cinza", "#8d9196"), "pedra": ("Pedra_mureta", "#cbbfa8"), "pedra_escura": ("Pedra_mureta_escura", "#9e927e"),
        "concreto": ("Concreto_claro", "#d8d2c4"), "concreto_escuro": ("Concreto_escuro", "#a9a39a"),
        "tronco": ("Tronco", "#6b4a2b"), "palma": ("Folha_palmeira", "#5da035"), "coco": ("Coco", "#8a6a2a"),
        "arbusto": ("Arbusto", "#4b8c32"), "flor_rosa": ("Flor_rosa", "#e86aa0"), "flor_verm": ("Flor_vermelha", "#d9403a"), "flor_amar": ("Flor_amarela", "#f2c53d"),
        "vidro": ("Vidro", "#5c7f93"), "lampada": ("Lampada", "#fff1b8"), "lixeira": ("Lixeira_azul", "#2f6fb8"),
        "quadra_azul": ("Quadra_azul", "#3f6aa8"), "quadra_borda": ("Quadra_borda_verde", "#4e8a6a"), "quadra_verm": ("Quadra_vermelho", "#c8483a"),
        "alambrado": ("Alambrado", "#3a4a44"), "tabela": ("Tabela_branca", "#f1f1ee"), "aro": ("Aro_laranja", "#e2602a"),
        "hall_laranja": ("Hall_parede_laranja", "#d9773f"), "hall_branco": ("Hall_parede_branca", "#efe8dc"), "hall_creme": ("Hall_parede_creme", "#e7d6b8"),
        "laje": ("Laje_cinza", "#b9b2a4"), "interior": ("Interior_parede", "#f4efe6"), "piso_interno": ("Piso_interno", "#cdbfa9"),
        "porta_cinza": ("Porta_cinza", "#6f7378"), "porta_madeira": ("Porta_madeira", "#7a4b2a"), "enrolar": ("Porta_enrolar", "#9aa0a6"),
        "amarelo": ("Pintura_amarela", "#f0c040"), "lona_verm": ("Lona_vermelha", "#d8343a"), "lona_branca": ("Lona_branca", "#f3f0e8"),
        "lona_amarela": ("Lona_amarela", "#f2c330"), "telha_metal": ("Telha_metalica", "#a7adb3"), "mural": ("Mural_chaveamento", "#2b3f6b"),
        "caixa_agua": ("Caixa_dagua_azul", "#3a78c2"), "agua": ("Agua", "#4aa7c9"), "policarbonato": ("Policarbonato", "#d9e6ea"),
    }
    nome_m, cor = tabela[nome]
    extra = {}
    if nome in ("vidro",): extra = dict(rough=0.2)
    if nome in ("metal", "metal_cinza", "aro"): extra = dict(rough=0.45, metal=0.5)
    if nome == "lampada": extra = dict(emis=cor_srgb("#ffe9a8"))
    if nome == "alambrado": extra = dict(alpha=0.45, rough=0.6, metal=0.3)
    if nome == "policarbonato": extra = dict(alpha=0.6, rough=0.3)
    return mat(nome_m, cor_srgb(cor), **extra)

def mat_lona(cor_hex, nome):
    return mat("Lona_" + nome, cor_srgb(cor_hex), rough=0.7)

def colecao(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome)
        (pai or bpy.context.scene.collection).children.link(c)
    return c

def empty(nome, loc, col, parent=None):
    e = bpy.data.objects.new(nome, None)
    e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = 1.0
    e.location = loc
    col.objects.link(e)
    if parent:
        e.parent = parent
        e.matrix_parent_inverse = Matrix.Translation(parent.location).inverted()
    return e

class Malha:
    """acumula geometria em coordenadas de MUNDO; vira um objeto com pivô em `pivo`."""
    def __init__(self):
        self.v = []; self.f = []; self.fm = []; self.mats = []
    def mi(self, m):
        if m not in self.mats: self.mats.append(m)
        return self.mats.index(m)
    def add(self, verts, faces, m):
        b = len(self.v); mi = self.mi(m)
        self.v += [Vector(x) for x in verts]
        self.f += [tuple(b + i for i in fc) for fc in faces]
        self.fm += [mi] * len(faces)
    def prisma(self, pts2d, z0, z1, m, m_topo=None, tampa_baixo=True, lados=True):
        pts = anti_horario([Vector(p) for p in pts2d]); k = len(pts)
        verts = [(p.x, p.y, z0) for p in pts] + [(p.x, p.y, z1) for p in pts]
        faces = [tuple(range(k, 2 * k))]; mats = [m_topo or m]
        if tampa_baixo: faces.append(tuple(range(k))[::-1]); mats.append(m)
        if lados:
            for i in range(k):
                j = (i + 1) % k; faces.append((i, j, k + j, k + i)); mats.append(m)
        for fc, mm in zip(faces, mats):
            self.add([], [], mm)  # garante material
        b = len(self.v); self.v += [Vector(x) for x in verts]
        for fc, mm in zip(faces, mats):
            self.f.append(tuple(b + i for i in fc)); self.fm.append(self.mi(mm))
    def caixa(self, cx, cy, z0, sx, sy, sz, m, rot=0.0):
        c, s = math.cos(rot), math.sin(rot)
        pts = [(-sx / 2, -sy / 2), (sx / 2, -sy / 2), (sx / 2, sy / 2), (-sx / 2, sy / 2)]
        pts = [(cx + x * c - y * s, cy + x * s + y * c) for x, y in pts]
        self.prisma(pts, z0, z0 + sz, m)
    def cilindro(self, cx, cy, z0, r0, h, m, n=12, r1=None, tampa=True):
        r1 = r0 if r1 is None else r1
        base = [(cx + r0 * math.cos(2 * math.pi * i / n), cy + r0 * math.sin(2 * math.pi * i / n), z0) for i in range(n)]
        topo = [(cx + r1 * math.cos(2 * math.pi * i / n), cy + r1 * math.sin(2 * math.pi * i / n), z0 + h) for i in range(n)]
        faces = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
        if tampa: faces += [tuple(range(n))[::-1], tuple(range(n, 2 * n))]
        self.add(base + topo, faces, m)
    def esfera(self, c, r, m, sub=1, esc=(1, 1, 1)):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
        verts = [(c[0] + v.co.x * esc[0], c[1] + v.co.y * esc[1], c[2] + v.co.z * esc[2]) for v in bm.verts]
        bm.verts.index_update()
        faces = [tuple(v.index for v in f.verts) for f in bm.faces]
        bm.free(); self.add(verts, faces, m)
    def faixa(self, esq, dir_, z, m, z_lado=None, m_lado=None):
        """tapete entre duas polilinhas (mesmo nº de pontos); se z_lado: paredes laterais até z_lado."""
        k = len(esq); b = len(self.v)
        self.v += [Vector((p.x, p.y, z)) for p in esq] + [Vector((p.x, p.y, z)) for p in dir_]
        mi = self.mi(m)
        for i in range(k - 1):
            self.f.append((b + i, b + i + 1, b + k + i + 1, b + k + i)); self.fm.append(mi)
        if z_lado is not None:
            ml = self.mi(m_lado or m); b2 = len(self.v)
            self.v += [Vector((p.x, p.y, z_lado)) for p in esq] + [Vector((p.x, p.y, z_lado)) for p in dir_]
            for i in range(k - 1):
                self.f.append((b + i + 1, b + i, b2 + i, b2 + i + 1)); self.fm.append(ml)
                self.f.append((b + k + i, b + k + i + 1, b2 + k + i + 1, b2 + k + i)); self.fm.append(ml)
    def objeto(self, nome, col, pivo=(0, 0, 0), parent=None):
        pv = Vector(pivo)
        me = bpy.data.meshes.new(nome)
        me.from_pydata([v - pv for v in self.v], [], self.f)
        for m in self.mats: me.materials.append(m)
        for p, i in zip(me.polygons, self.fm): p.material_index = i
        me.validate(); me.update()
        uv = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            mt = me.materials[poly.material_index] if len(me.materials) else None
            t = TILE.get(mt.name, 1.0) if mt else 1.0
            nrm = poly.normal
            for li in poly.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co + pv
                if isinstance(t, tuple):
                    uv.data[li].uv = ((co.x - t[0]) / (t[2] - t[0]), (co.y - t[1]) / (t[3] - t[1]))
                elif abs(nrm.z) > 0.6:
                    uv.data[li].uv = (co.x / t, co.y / t)
                else:
                    tx, ty = -nrm.y, nrm.x; L = math.hypot(tx, ty) or 1.0
                    uv.data[li].uv = ((co.x * tx + co.y * ty) / L / t, co.z / t)
        ob = bpy.data.objects.new(nome, me); ob.location = pv
        col.objects.link(ob)
        if parent:
            ob.parent = parent
            ob.matrix_parent_inverse = Matrix.Translation(parent.location).inverted()
        return ob

def poste(nome, p, col, h=3.6, parent=None):
    m = Malha(); x, y = p.x, p.y
    m.cilindro(x, y, 0.0, 0.22, 0.45, M("metal"), n=10, r1=0.14)
    m.cilindro(x, y, 0.45, 0.07, h - 0.45, M("metal"), n=8, r1=0.05)
    m.caixa(x, y, h, 0.22, 0.22, 0.06, M("metal"))
    m.caixa(x, y, h + 0.06, 0.34, 0.34, 0.42, M("lampada"))
    # tampa piramidal
    b = len(m.v); mi = m.mi(M("metal"))
    m.v += [Vector((x - 0.2, y - 0.2, h + 0.48)), Vector((x + 0.2, y - 0.2, h + 0.48)), Vector((x + 0.2, y + 0.2, h + 0.48)), Vector((x - 0.2, y + 0.2, h + 0.48)), Vector((x, y, h + 0.78))]
    for i in range(4):
        m.f.append((b + i, b + (i + 1) % 4, b + 4)); m.fm.append(mi)
    m.f.append((b + 3, b + 2, b + 1, b + 0)); m.fm.append(mi)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)

def banco(nome, p, ang, col, parent=None):
    """banco de madeira 1,8 m; frente virada para o ângulo `ang`."""
    m = Malha(); x, y = p.x, p.y
    c, s = math.cos(ang), math.sin(ang)
    def loc(u, v): return (x + u * c - v * s, y + u * s + v * c)   # u = lateral, v = frente(+)
    for u in (-0.8, 0.8):           # pés de ferro
        for v in (-0.15, 0.15):
            px, py = loc(u, v); m.caixa(px, py, 0.0, 0.06, 0.06, 0.45, M("metal"), rot=ang)
        px, py = loc(u, -0.2); m.caixa(px, py, 0.45, 0.06, 0.06, 0.5, M("metal"), rot=ang)
    for v in (-0.17, 0.0, 0.17):    # assento 3 ripas
        px, py = loc(0, v); m.caixa(px, py, 0.45, 1.8, 0.14, 0.04, M("madeira2"), rot=ang)
    for zz in (0.6, 0.78):          # encosto 2 ripas
        px, py = loc(0, -0.2); m.caixa(px, py, zz, 1.8, 0.04, 0.12, M("madeira2"), rot=ang)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)

def mesa_bancos(nome, p, ang, col, parent):
    m = Malha(); x, y = p.x, p.y; c, s = math.cos(ang), math.sin(ang)
    def loc(u, v): return (x + u * c - v * s, y + u * s + v * c)
    px, py = loc(0, 0); m.caixa(px, py, 0.72, 1.8, 0.8, 0.05, M("madeira2"), rot=ang)
    for u in (-0.7, 0.7):
        for v in (-0.3, 0.3):
            px, py = loc(u, v); m.caixa(px, py, 0.0, 0.08, 0.08, 0.72, M("madeira"), rot=ang)
    for v in (-0.75, 0.75):
        px, py = loc(0, v); m.caixa(px, py, 0.43, 1.8, 0.3, 0.05, M("madeira2"), rot=ang)   # assento a 0,48 m (NPCs)
        for u in (-0.7, 0.7):
            px, py = loc(u, v); m.caixa(px, py, 0.0, 0.08, 0.08, 0.43, M("madeira"), rot=ang)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)
def arbusto_proc(nome, p, col, flores=True, parent=None, r=None):
    m = Malha(); x, y = p.x, p.y; r = r or rng.uniform(0.6, 1.1)
    m.esfera((x, y, r * 0.55), r, M("arbusto"), sub=1, esc=(1, 1, 0.7))
    m.esfera((x + r * 0.5, y + r * 0.2, r * 0.45), r * 0.7, M("arbusto"), sub=1, esc=(1, 1, 0.7))
    if flores:
        fl = rng.choice(["flor_rosa", "flor_verm", "flor_amar"])
        for k in range(6):
            a = rng.uniform(0, 6.28); d = rng.uniform(0, r * 0.9)
            m.esfera((x + math.cos(a) * d, y + math.sin(a) * d, r * 0.55 + r * 0.6), 0.12, M(fl), sub=0)
    return m.objeto(nome, col, pivo=(x, y, 0), parent=parent)
# ------------------------------------------------------------------ instâncias dos assets do 02_correcoes_0310 (coleção Biblioteca_assets)
LIB_H = {"LIB_Arvore_A": 7.15, "LIB_Arvore_B": 10.74, "LIB_Arvore_Willow": 8.85, "LIB_Arbusto_A": 1.98, "LIB_Arbusto_B": 2.04, "LIB_Palmeira": 9.44, "LIB_Poste_rua": 9.0, "LIB_Poste_rua_caixa": 9.0, "LIB_Palmeira3D_1": 9.6, "LIB_Palmeira3D_2": 9.6, "LIB_Palmeira3D_3": 9.6}

def inst(nome, lib, p, col, h=None, rot=None, parent=None, z=0.0):
    me = bpy.data.objects[lib].data
    ob = bpy.data.objects.new(nome, me)
    ob.location = (p.x, p.y, z)
    ob.rotation_euler = (0, 0, rng.uniform(0, 6.283) if rot is None else rot)
    if h: ob.scale = (h / LIB_H[lib],) * 3
    col.objects.link(ob)
    if parent:
        ob.parent = parent
        ob.matrix_parent_inverse = Matrix.Translation(parent.location).inverted()
    return ob

def arvore(nome, p, col, tipo="verde", h=None, parent=None):
    if tipo == "jacaranda":
        ob = inst(nome, "LIB_Arvore_B", p, col, h=h or 9.0, parent=parent)
        jac = M("jacaranda")
        for i, sl in enumerate(ob.material_slots):
            if sl.material and "folha" in sl.material.name:
                sl.link = 'OBJECT'; sl.material = jac
        return ob
    lib = rng.choice(["LIB_Arvore_A", "LIB_Arvore_A", "LIB_Arvore_B", "LIB_Arvore_Willow"])
    return inst(nome, lib, p, col, h=h or rng.uniform(6.5, 9.5), parent=parent)

def lib_palmeiras():
    """3 variantes de palmeira 3D (tronco anelado curvo + 11 folhas arqueadas com folíolos), 9 m, na Biblioteca_assets."""
    lib = colecao("Biblioteca_assets")
    for v in range(3):
        nome = f"LIB_Palmeira3D_{v + 1}"
        if bpy.data.objects.get(nome): continue
        r = random.Random(100 + v); m = Malha(); H = 9.0
        incl = r.uniform(0, 6.28); k_incl = (0.03, 0.07, 0.11)[v]; seg = 14; n = 8; pts = []
        for i in range(seg + 1):
            z = H * i / seg; d = k_incl * z * z / H
            pts.append(Vector((math.cos(incl) * d, math.sin(incl) * d, z)))
        for i in range(seg):
            r0 = 0.24 - 0.08 * i / seg; r1 = 0.24 - 0.08 * (i + 1) / seg
            anel = 1.06 if i % 2 == 0 else 1.0
            base = [(pts[i].x + r0 * anel * math.cos(2 * math.pi * j / n), pts[i].y + r0 * anel * math.sin(2 * math.pi * j / n), pts[i].z) for j in range(n)]
            topo = [(pts[i + 1].x + r1 * math.cos(2 * math.pi * j / n), pts[i + 1].y + r1 * math.sin(2 * math.pi * j / n), pts[i + 1].z) for j in range(n)]
            fc = [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
            if i == 0: fc.append(tuple(range(n))[::-1])
            m.add(base + topo, fc, M("tronco"))
        t = pts[-1]
        m.esfera((t.x, t.y, t.z + 0.1), 0.32, M("palma"), sub=1, esc=(1, 1, 1.3))
        for k in range(4):
            a = 2 * math.pi * k / 4; m.esfera((t.x + math.cos(a) * 0.3, t.y + math.sin(a) * 0.3, t.z - 0.15), 0.15, M("coco"), sub=1)
        nf = 11
        for k in range(nf):
            a = 2 * math.pi * k / nf + r.uniform(-0.15, 0.15); L = r.uniform(3.0, 3.8); ca, sa = math.cos(a), math.sin(a)
            subida = r.uniform(0.6, 1.4); queda = r.uniform(2.0, 3.0); segs = 8
            eixo = []
            for i in range(segs + 1):
                u = i / segs
                eixo.append(Vector((t.x + ca * u * L, t.y + sa * u * L, t.z + 0.2 + math.sin(u * 2.0) * subida - u * u * queda)))
            # raque fina
            for i in range(segs):
                p0, p1 = eixo[i], eixo[i + 1]
                m.add([(p0.x - sa * 0.04, p0.y + ca * 0.04, p0.z), (p0.x + sa * 0.04, p0.y - ca * 0.04, p0.z), (p1.x + sa * 0.03, p1.y - ca * 0.03, p1.z), (p1.x - sa * 0.03, p1.y + ca * 0.03, p1.z)], [(0, 1, 2, 3), (3, 2, 1, 0)], M("palma"))
            # folíolos em V (dois lados), pendendo
            for i in range(1, segs):
                u = i / segs; p0 = eixo[i]; w = 0.95 * math.sin(math.pi * min(1.0, u * 1.1))
                for sg in (-1, 1):
                    ponta = Vector((p0.x - sa * w * sg + ca * 0.25, p0.y + ca * w * sg + sa * 0.25, p0.z - 0.35 * w))
                    q0 = eixo[i - 1]; q1 = eixo[i + 1] if i + 1 <= segs else p0
                    vv = [tuple(q0), tuple(p0), tuple(ponta)]
                    m.add(vv, [(0, 1, 2), (2, 1, 0)], M("palma"))
        ob = m.objeto(nome, lib)
        LIB_H[nome] = H + 0.6
    for lc in bpy.context.view_layer.layer_collection.children:
        if lc.collection == lib: lc.exclude = True

def palmeira(nome, p, col, h=None, parent=None):
    lib_palmeiras()
    return inst(nome, f"LIB_Palmeira3D_{rng.randint(1, 3)}", p, col, h=h or rng.uniform(6.5, 9.5), parent=parent)

def arbusto(nome, p, col, flores=True, parent=None, r=None):
    e = inst(nome, rng.choice(["LIB_Arbusto_A", "LIB_Arbusto_B"]), p, col, h=rng.uniform(1.0, 1.6), parent=parent)
    return e

def poste_rua(nome, p, yaw, col, caixa=False):
    return inst(nome, "LIB_Poste_rua_caixa" if caixa else "LIB_Poste_rua", p, col, rot=yaw)
def enquadrar_topo():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                r = [x for x in a.regions if x.type == 'WINDOW'][0]
                with bpy.context.temp_override(window=w, area=a, region=r):
                    bpy.ops.view3d.view_axis(type='TOP')
                    bpy.ops.view3d.view_all()
                return

def foto(nome, pos, alvo, orto=None, lente=35):
    cam = bpy.data.objects.get("Cam_foto")
    if cam is None:
        cd = bpy.data.cameras.new("Cam_foto"); cam = bpy.data.objects.new("Cam_foto", cd)
        bpy.context.scene.collection.objects.link(cam)
    cam.data.clip_end = 3000; cam.data.clip_start = 2.0
    sh = bpy.context.scene.display.shading
    sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = False; sh.show_cavity = True; sh.cavity_type = 'WORLD'
    if orto:
        cam.data.type = 'ORTHO'; cam.data.ortho_scale = orto
    else:
        cam.data.type = 'PERSP'; cam.data.lens = lente
    cam.location = Vector(pos)
    dirv = (Vector(alvo) - Vector(pos)).normalized()
    cam.rotation_euler = dirv.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = cam
    bpy.context.view_layer.update()
    w = bpy.context.scene.world or bpy.data.worlds.new("Ceu")
    bpy.context.scene.world = w; w.color = (0.45, 0.65, 0.9)
    sh.background_type = 'WORLD'
    bpy.ops.render.opengl(write_still=False, view_context=False)
    pasta = os.path.join(os.path.dirname(os.path.abspath(__file__)), "fotos"); os.makedirs(pasta, exist_ok=True)
    cam_path = os.path.join(pasta, nome + ".png")
    bpy.data.images["Render Result"].save_render(cam_path)
    return cam_path

