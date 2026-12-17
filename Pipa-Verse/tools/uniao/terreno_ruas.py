# Reelo City (planta geral aprovada): planície de grama + morro com árvores em volta + ruas ligando os bairros.
# Terreno: grade de 4 m com buraco no Morro_miolo da Vila (X ±160, Y −240..136). Dentro de ±450 usa o campo de altura da
# Vila (morro_altura.npy) para emendar sem degrau; o morro da Vila (sul) continua como extremidade do mapa.
import bpy, bmesh, json, math, os, random
import numpy as np
from mathutils import Vector, Matrix
random.seed(11)
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
NPY = os.path.join(RAIZ, "cenarios", "Mapa Relo City", "Vila do Relo", "morro_altura.npy")
TEX = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Texturas")
ETAPAS = globals().get("ETAPAS", ["terreno", "ruas", "arvores_morro"])
PLANO = -0.12
# ---------------- bairros: retângulo no mundo + altura do chão na borda (layout_aprovado.py)
BAIRROS = {
    "LajeNova": (-10 - 170, -10 + 170, 290 - 115, 290 + 130, -0.2),
    "Arena":    (371 - 171, 371 + 171, 49 - 154, 49 + 119, 0.0),
    "Centro":   (340 - 164.84, 340 + 164.84, 343.5 - 161.5, 343.5 + 161.5, 0.0),
    "Parque":   (736 - 196, 736 + 196, 439 - 146, 439 + 146, 0.0),
    "Praca":    (736 - 189.3, 736 + 189.3, 151 - 128.1, 151 + 128.1, 0.02),
}
MIOLO = (-160.0, 160.0, -240.0, 136.0)
CIDADE = (-205.0, 945.0, -120.0, 600.0)
# ---------------- ruas: (polilinha, z início, z fim). Pista 9 m + calçadas de 2,5 m. Dez ligações da planta aprovada:
RUAS = {
    "Rua_Vila_Norte":      ([(-20, 74), (-20, 143), (200, 143)], 0.03, 0.0),          # sai da avenida da Vila → Arena (Vila–Arena)
    "Rua_Lateral_Oeste":   ([(167.5, 143), (167.5, 499), (175.2, 499)], 0.0, 0.0),    # rua lateral esquerda do Centro (Vila–Centro)
    "Rua_Vila_Laje":       ([(-60, 143), (-60, 226.5)], 0.0, -0.03),                  # Vila ↔ Laje (nível baixo)
    "Rua_Laje_Centro":     ([(117.8, 231.0), (175.2, 231.0)], -0.03, 0.0),            # Laje (rua baixa) ↔ Centro
    "Rua_Centro_Arena":    ([(338.2, 182.0), (338.2, 168.0)], 0.0, 0.0),              # eixo sul do Centro → Arena
    "Rua_Arena_Praca":     ([(542.0, 60.0), (551.7, 60.0)], 0.0, 0.02),
    "Rua_Centro_Praca":    ([(504.84, 230.0), (551.7, 230.0)], 0.0, 0.02),
    "Rua_Centro_Parque":   ([(504.84, 429.0), (540.0, 429.0)], 0.0, 0.0),             # saída W3 do Parque
    "Rua_Centro_Parque_N": ([(504.84, 499.0), (540.0, 499.0)], 0.0, 0.0),             # anel norte → W4 (Laje–Parque pela borda)
    "Rua_Parque_Praca":    ([(836.0, 293.0), (836.0, 279.1)], 0.0, 0.02),
}
PISTA, CALC, H_CALC = 4.5, 2.5, 0.15

campo = np.load(NPY)
def npy_h(x, y):
    if abs(x) > 449.9 or abs(y) > 449.9: return None
    fx = (x + 450) / 0.5; fy = (y + 450) / 0.5; i = int(fy); j = int(fx); ty = fy - i; tx = fx - j
    a = campo[i, j]; b = campo[i, j + 1]; c = campo[i + 1, j]; d = campo[i + 1, j + 1]
    return float((a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty)
def ss(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def dist_ret(x, y, r):
    return math.hypot(max(r[0] - x, 0, x - r[1]), max(r[2] - y, 0, y - r[3]))
def dentro(x, y, r, m=0.0): return r[0] - m <= x <= r[1] + m and r[2] - m <= y <= r[3] + m
def ruido(x, y, s, sem):
    return (math.sin(x / s + sem) * math.cos(y / (s * 1.3) - sem * 0.7) + 0.5 * math.sin((x + y) / (s * 0.6) + sem * 2.1)) / 1.5
def dist_polilinha(x, y, pts):
    best = (1e9, 0.0); acc = 0.0; tot = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts[:-1], pts[1:]))
    for a, b in zip(pts[:-1], pts[1:]):
        L = math.hypot(b[0] - a[0], b[1] - a[1]); ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L
        t = max(0.0, min(L, (x - a[0]) * ux + (y - a[1]) * uy)); px, py = a[0] + ux * t, a[1] + uy * t
        d = math.hypot(x - px, y - py)
        if d < best[0]: best = (d, (acc + t) / tot)
        acc += L
    return best
def z_rua(nome, x, y, t):
    """Altura da pista: linear entre as pontas; dentro do chão da Vila acompanha o chão dela."""
    pts, z0, z1 = RUAS[nome]
    if False:
        h = npy_h(x, y); return (h if h is not None else 0.0) + 0.04
    return z0 + (z1 - z0) * t

LAJE_PISO = (-180.0, 160.0, 175.0, 380.0)    # Chao_Nivel_Baixo da Laje (tem rua abaixo de zero)
CHAO_Z = -0.02
def altura(x, y):
    """Bairros e ruas em chão plano de grama; em volta da cidade, morro (onde fica o cinturão de árvores)."""
    if dentro(x, y, LAJE_PISO, -2.0): return -0.9
    d = dist_ret(x, y, CIDADE)
    if d <= 8: return CHAO_Z
    return CHAO_Z + 58 * ss(8, 150, d) * (0.85 + 0.3 * ruido(x, y, 80, 3.1)) + 4 * ruido(x, y, 22, 5.7) * ss(8, 60, d)
def mat_textura(nome, base, tile):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; bs = nt.nodes["Principled BSDF"]
    uv = nt.nodes.new("ShaderNodeUVMap"); t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(os.path.join(TEX, base + "_cor.jpg"), check_existing=True); nt.links.new(uv.outputs[0], t.inputs[0]); nt.links.new(t.outputs[0], bs.inputs["Base Color"])
    n = nt.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(os.path.join(TEX, base + "_normal.jpg"), check_existing=True); n.image.colorspace_settings.name = 'Non-Color'
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(uv.outputs[0], n.inputs[0]); nt.links.new(n.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], bs.inputs["Normal"])
    bs.inputs["Roughness"].default_value = 0.95
    px = np.empty(4 * 16 * 16, np.float32); tmp = t.image.copy(); tmp.scale(16, 16); tmp.pixels.foreach_get(px); bpy.data.images.remove(tmp)
    m.diffuse_color = (*px.reshape(-1, 4)[:, :3].mean(0), 1); m["tile"] = tile; m["textura"] = base
    return m
def col(nome):
    c = bpy.data.collections.get(nome)
    if c is None: c = bpy.data.collections.new(nome); bpy.data.collections["Reelo_City"].children.link(c)
    return c
def limpa(c):
    ids = list(c.objects)
    if ids: bpy.data.batch_remove(ids=ids)

def etapa_terreno():
    c = col("Terreno_cidade"); limpa(c)
    X0, Y0, CEL = -352.0, -280.0, 4.0; NXc, NYc = 363, 258          # x −352..1100, y −280..752
    xs = X0 + CEL * np.arange(NXc + 1); ys = Y0 + CEL * np.arange(NYc + 1)
    H = np.empty((NYc + 1, NXc + 1), np.float32)
    for i, y in enumerate(ys):
        for j, x in enumerate(xs): H[i, j] = altura(float(x), float(y))
    np.save(os.path.join(RAIZ, "tools", "uniao", "terreno_altura.npy"), H)
    json.dump(dict(x0=X0, y0=Y0, cel=CEL, nx=NXc + 1, ny=NYc + 1), open(os.path.join(RAIZ, "tools", "uniao", "terreno_altura.json"), "w"))
    V = [(float(xs[j]), float(ys[i]), float(H[i, j])) for i in range(NYc + 1) for j in range(NXc + 1)]
    F = []; MI = []
    for i in range(NYc):
        for j in range(NXc):
            cx, cy = xs[j] + CEL / 2, ys[i] + CEL / 2
            a = i * (NXc + 1) + j; F.append((a, a + 1, a + NXc + 2, a + NXc + 1))
            dz = max(abs(H[i, j + 1] - H[i, j]), abs(H[i + 1, j] - H[i, j])); MI.append(1 if dz / CEL > 0.6 else 0)
    me = bpy.data.meshes.new("Chao_grama_cidade"); me.from_pydata(V, [], F); MI = [0] * len(F)
    me.materials.append(mat_textura("Grama_campo", "grama", 4.0))
    me.polygons.foreach_set("material_index", MI); me.validate(); me.update()
    uv = me.uv_layers.new(name="UVMap"); co = np.array([v.co[:2] for v in me.vertices]) / 4.0
    li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li); uv.data.foreach_set("uv", co[li].astype(np.float32).ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    c.objects.link(bpy.data.objects.new("Chao_grama_cidade", me))
    print("terreno:", len(V), "vértices,", len(F), "faces; altura", round(float(H.min()), 2), "a", round(float(H.max()), 2))

def outra_rua_perto(nome, x, y, folga):
    for n2, (p2, a, b) in RUAS.items():
        if n2 != nome and dist_polilinha(x, y, p2)[0] < PISTA + folga: return True
    return False

def etapa_ruas():
    c = col("Ruas_ligacao"); limpa(c)
    asf = bpy.data.materials.get("Asfalto"); calc = bpy.data.materials.get("Calcada_mosaico"); mf = bpy.data.materials.get("Meio_fio"); am = bpy.data.materials.get("Faixa_amarela")
    poste = next((m for m in bpy.data.meshes if m.name.split(".")[0] == "PosteGLB_Simples"), None)
    arv = [m for m in bpy.data.meshes if m.name.split(".")[0] in ("ArvGLB_folhas", "ArvGLB_copa")]
    n_poste = n_arv = 0
    for nome, (pts, z0, z1) in RUAS.items():
        tot = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts[:-1], pts[1:]))
        quads = []; acc = 0.0
        for k, (a, b) in enumerate(zip(pts[:-1], pts[1:])):
            L = math.hypot(b[0] - a[0], b[1] - a[1]); ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L; nx, ny = -uy, ux
            e0 = (PISTA + CALC) if k > 0 else 0.0; e1 = (PISTA + CALC) if k < len(pts) - 2 else 0.0
            passos = max(1, int((L + e0 + e1) / 4))
            for s in range(passos):
                ta = -e0 + (L + e0 + e1) * s / passos; tb = -e0 + (L + e0 + e1) * (s + 1) / passos
                ca = (a[0] + ux * ta, a[1] + uy * ta); cb = (a[0] + ux * tb, a[1] + uy * tb)
                za = z_rua(nome, ca[0], ca[1], min(1, max(0, (acc + ta) / tot))); zb = z_rua(nome, cb[0], cb[1], min(1, max(0, (acc + tb) / tot)))
                for d0, d1, zoff, mi in ((-PISTA, PISTA, 0.012, 0), (-PISTA - CALC, -PISTA, H_CALC, 1), (PISTA, PISTA + CALC, H_CALC, 1)):
                    if mi == 1:
                        dm = (d0 + d1) / 2; cx = (ca[0] + cb[0]) / 2 + nx * dm; cy = (ca[1] + cb[1]) / 2 + ny * dm
                        if outra_rua_perto(nome, cx, cy, 0.6): continue                       # cruzamento: calçada abre
                        if any(dentro(cx, cy, r[:4], -0.5) for r in BAIRROS.values()): continue   # não invade o bairro
                    p = [(ca[0] + nx * d0, ca[1] + ny * d0, za + zoff), (cb[0] + nx * d0, cb[1] + ny * d0, zb + zoff),
                         (cb[0] + nx * d1, cb[1] + ny * d1, zb + zoff), (ca[0] + nx * d1, ca[1] + ny * d1, za + zoff)]
                    quads.append((*p, mi))
                    if mi == 1:   # meio-fio do lado da pista
                        dl = d1 if d0 < 0 else d0
                        q0 = (ca[0] + nx * dl, ca[1] + ny * dl); q1 = (cb[0] + nx * dl, cb[1] + ny * dl)
                        quads.append(((q0[0], q0[1], za), (q1[0], q1[1], zb), (q1[0], q1[1], zb + zoff), (q0[0], q0[1], za + zoff), 2))
            t = 2.0   # faixa central amarela dupla tracejada
            while t + 3 < L - 2:
                cx, cy = a[0] + ux * t, a[1] + uy * t
                zz = z_rua(nome, cx, cy, (acc + t) / tot) + 0.02
                for off in (-0.12, 0.12):
                    p0 = (cx + nx * (off - 0.06), cy + ny * (off - 0.06)); p1 = (p0[0] + ux * 3, p0[1] + uy * 3)
                    quads.append(((*p0, zz), (*p1, zz), (p1[0] + nx * 0.12, p1[1] + ny * 0.12, zz), (p0[0] + nx * 0.12, p0[1] + ny * 0.12, zz), 3))
                t += 7.0
            acc += L
        V = []; F = []; MI = []
        for q in quads:
            k = len(V); V += list(q[:4]); F.append((k, k + 1, k + 2, k + 3)); MI.append(q[4])
        me = bpy.data.meshes.new(nome); me.from_pydata(V, [], F)
        for m in (asf, calc, mf, am): me.materials.append(m)
        me.polygons.foreach_set("material_index", MI); me.validate(); me.update()
        tiles = np.array([m.get("tile", 3.0) if m else 3.0 for m in me.materials], np.float32)
        co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
        li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li)
        lt = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_total", lt)
        pm = np.repeat(np.array(MI), lt); nr = np.empty(len(me.polygons) * 3, np.float32); me.polygons.foreach_get("normal", nr); nr = np.repeat(np.abs(nr.reshape(-1, 3)), lt, axis=0)
        p = co[li]; e = np.argmax(nr, 1); u = np.where(e == 0, p[:, 1], p[:, 0]); v = np.where(e == 2, p[:, 1], p[:, 2]); t_ = tiles[pm]
        me.uv_layers.new(name="UVMap").data.foreach_set("uv", np.stack([u / t_, v / t_], 1).astype(np.float32).ravel())
        c.objects.link(bpy.data.objects.new(nome, me))
        # postes a cada 35 m e árvores a cada 22 m (só em ruas com mais de 30 m, longe de cruzamentos e fora dos bairros)
        acc = 0.0
        for a, b in zip(pts[:-1], pts[1:]):
            L = math.hypot(b[0] - a[0], b[1] - a[1]); ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L; nx, ny = -uy, ux; ang = math.atan2(uy, ux)
            if L < 30: acc += L; continue
            t = 12.0; lado = 1
            while poste and t < L - 10:
                x, y = a[0] + ux * t + nx * (PISTA + 0.6) * lado, a[1] + uy * t + ny * (PISTA + 0.6) * lado
                if not outra_rua_perto(nome, x, y, 6) and not any(dentro(x, y, r[:4], 1) for r in BAIRROS.values()) and not dentro(x, y, MIOLO, 1):
                    o = bpy.data.objects.new(f"Poste_{nome}_{n_poste:03d}", poste); c.objects.link(o)
                    o.location = (x, y, z_rua(nome, a[0] + ux * t, a[1] + uy * t, (acc + t) / tot) + H_CALC); o.rotation_euler = (0, 0, ang + (-math.pi / 2 if lado > 0 else math.pi / 2)); n_poste += 1
                lado = -lado; t += 35.0
            t = 6.0
            while arv and t < L - 5:
                for lado in (-1, 1):
                    x, y = a[0] + ux * t + nx * (PISTA + CALC - 0.8) * lado, a[1] + uy * t + ny * (PISTA + CALC - 0.8) * lado
                    if outra_rua_perto(nome, x, y, 8) or any(dentro(x, y, r[:4], 1) for r in BAIRROS.values()) or dentro(x, y, MIOLO, 1): continue
                    o = bpy.data.objects.new(f"Arvore_{nome}_{n_arv:03d}", random.choice(arv)); c.objects.link(o)
                    o.location = (x, y, z_rua(nome, a[0] + ux * t, a[1] + uy * t, (acc + t) / tot) + H_CALC); o.rotation_euler = (0, 0, random.uniform(0, 6.28))
                    s = random.uniform(0.8, 1.05); o.scale = (s, s, s); n_arv += 1
                t += 22.0
            acc += L
    print("ruas:", len(RUAS), "postes:", n_poste, "árvores de rua:", n_arv)

def etapa_arvores_morro():
    """Árvores no morro em volta da cidade (15–150 m fora do retângulo), assentadas no terreno, em blocos de ~100 por malha."""
    c = col("Arvores_morro"); limpa(c)
    H = np.load(os.path.join(RAIZ, "tools", "uniao", "terreno_altura.npy")); X0, Y0, CEL = -352.0, -280.0, 4.0
    def hh(x, y):
        j = (x - X0) / CEL; i = (y - Y0) / CEL; i0 = int(i); j0 = int(j); ti = i - i0; tj = j - j0
        if i0 < 0 or j0 < 0 or i0 >= H.shape[0] - 1 or j0 >= H.shape[1] - 1: return None
        return float((H[i0, j0] * (1 - tj) + H[i0, j0 + 1] * tj) * (1 - ti) + (H[i0 + 1, j0] * (1 - tj) + H[i0 + 1, j0 + 1] * tj) * ti)
    leves = []
    for base, alvo in (("ArvGLB_copa", 1500), ("ArvGLB_folhas", 1800)):
        nome = base + "_morro"
        if bpy.data.meshes.get(nome): leves.append(bpy.data.meshes[nome]); continue
        src = next((m for m in bpy.data.meshes if m.name.split(".")[0] == base), None)
        if src is None: continue
        tmp = bpy.data.objects.new("tmp_dec", src.copy()); bpy.context.scene.collection.objects.link(tmp)
        md = tmp.modifiers.new("d", 'DECIMATE'); md.ratio = min(1.0, alvo / max(1, len(src.polygons)))
        bpy.context.view_layer.update(); ev = tmp.evaluated_get(bpy.context.evaluated_depsgraph_get())
        me = bpy.data.meshes.new_from_object(ev); me.name = nome; dados = tmp.data
        bpy.data.objects.remove(tmp, do_unlink=True); bpy.data.meshes.remove(dados); leves.append(me)
    blocos = {}; n = 0; tent = 0
    while n < 2400 and tent < 80000:
        tent += 1
        x = random.uniform(-345, 1093); y = random.uniform(-273, 745)
        d = dist_ret(x, y, CIDADE)
        if d < 15: continue
        z0 = hh(x, y)
        if z0 is None or random.random() > 0.4 + 0.6 * ss(15, 90, d): continue
        k = (int((x + 352) // 160), int((y + 280) // 160))
        blocos.setdefault(k, []).append((x, y, z0 - 0.15, random.uniform(0, 6.28), random.uniform(0.9, 1.4), random.randrange(len(leves)))); n += 1
    for k, arvs in blocos.items():
        bm = bmesh.new()
        for (x, y, z, r, s_, qual) in arvs:
            tb = bmesh.new(); tb.from_mesh(leves[qual])
            for f in tb.faces: f.material_index = f.material_index + (0 if qual == 0 else len(leves[0].materials))
            bmesh.ops.transform(tb, matrix=Matrix.Translation((x, y, z)) @ Matrix.Rotation(r, 4, 'Z') @ Matrix.Scale(s_, 4), verts=tb.verts)
            m2 = bpy.data.meshes.new("_t"); tb.to_mesh(m2); tb.free(); bm.from_mesh(m2); bpy.data.meshes.remove(m2)
        me = bpy.data.meshes.new(f"Mata_borda_{k[0]}_{k[1]}"); bm.to_mesh(me); bm.free()
        for L_ in leves:
            for m in L_.materials: me.materials.append(m)
        c.objects.link(bpy.data.objects.new(me.name, me))
    print("árvores no morro:", n, "em", len(blocos), "blocos")

for et in ETAPAS:
    {"terreno": etapa_terreno, "ruas": etapa_ruas, "arvores_morro": etapa_arvores_morro}[et]()
bpy.context.view_layer.update()
