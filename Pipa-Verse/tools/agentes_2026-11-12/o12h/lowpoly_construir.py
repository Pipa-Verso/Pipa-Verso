# o12h 13/11/2026 — roda DENTRO do Blender (MCP): constrói o low poly dos 2 arbustos e das 3 vincas.
# Cada planta = cartões de "tufo de folhas" (textura renderizada do próprio LOD0, atlas 2x2 em lowpoly_tex/<planta>_folhas.png)
# espalhados na casca da copa do original (raios contra o LOD0) + alguns cartões internos para dar volume, e nos arbustos 4–5
# galhos de 5 lados com a casca original. Normais das folhas apontam para fora do volume (luz macia). Não mexe nos originais.
import bpy, bmesh, math, random
from mathutils import Vector, Quaternion

TEXD = r"D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12h/lowpoly_tex/"
BARK = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/PlantasPraca/tex/Bark012_1K-JPG_Color.jpg"
CFG = {  # s = lado do tufo (m), ext/inn = cartões externos/internos, ins = quanto o cartão entra na copa, gal = galhos
    "Arbusto_A":      dict(s=0.75, ext=120, inn=22, ins=0.08, gal=4, zb=0.6, topz=0.65, esp=0.18, anel=16, anelz=0.22),
    "Arbusto_B":      dict(s=0.85, ext=150, inn=28, ins=0.10, gal=5, zb=0.6, topz=0.65, esp=0.18, anel=18, anelz=0.22),
    "Vinca_vermelha": dict(s=0.50, ext=0, inn=0, ins=0.0, gal=0, zb=0.8, topz=0.55, esp=0.30, anel=0, anelz=0.18, km=75, kmo=0.6, cruz=1),
    "Vinca_rosa":     dict(s=0.50, ext=0, inn=0, ins=0.0, gal=0, zb=0.8, topz=0.55, esp=0.30, anel=0, anelz=0.18, km=75, kmo=0.6, cruz=1),
    "Vinca_branca":   dict(s=0.50, ext=0, inn=0, ins=0.0, gal=0, zb=0.8, topz=0.55, esp=0.30, anel=0, anelz=0.18, km=75, kmo=0.6, cruz=1),
}


def mat_folhas(n):
    m = bpy.data.materials.get(n + "_LP_folhas") or bpy.data.materials.new(n + "_LP_folhas")
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); b = nt.nodes.new('ShaderNodeBsdfPrincipled'); t = nt.nodes.new('ShaderNodeTexImage')
    im = bpy.data.images.load(TEXD + n + "_folhas.png", check_existing=True); im.reload(); t.image = im
    r = nt.nodes.new('ShaderNodeMath'); r.operation = 'ROUND'
    nt.links.new(t.outputs['Color'], b.inputs['Base Color']); nt.links.new(t.outputs['Alpha'], r.inputs[0]); nt.links.new(r.outputs[0], b.inputs['Alpha'])
    b.inputs['Roughness'].default_value = 1.0
    for k in ('Specular IOR Level', 'Specular'):
        if k in b.inputs: b.inputs[k].default_value = 0.0
    nt.links.new(b.outputs[0], o.inputs['Surface'])
    m.surface_render_method = 'DITHERED'; m.use_backface_culling = False
    return m


def mat_casca():
    m = bpy.data.materials.get("LP_casca") or bpy.data.materials.new("LP_casca")
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); b = nt.nodes.new('ShaderNodeBsdfPrincipled'); t = nt.nodes.new('ShaderNodeTexImage')
    t.image = bpy.data.images.load(BARK, check_existing=True)
    nt.links.new(t.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 0.9
    nt.links.new(b.outputs[0], o.inputs['Surface']); return m


def fib(n):
    pts = []; g = math.pi * (3 - math.sqrt(5))
    for i in range(n):
        z = 1 - (i + 0.5) / n * 1.25
        r = math.sqrt(max(0, 1 - z * z)); th = g * i; pts.append(Vector((r * math.cos(th), r * math.sin(th), z)))
    return pts


def construir(n, i):
    c = CFG[n]; rnd = random.Random(1234 + i)
    src = bpy.data.objects[n + "_LOD0"]; mw = src.matrix_world; inv = mw.inverted()
    bb = [mw @ Vector(v) for v in src.bound_box]
    lo = Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb))); hi = Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb)))
    ctr = (lo + hi) / 2; semi = (hi - lo) / 2
    base = Vector((src.location.x, src.location.y, 0))
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    cards = []
    tent = 0
    if c.get("km"):
        # vincas: um tufo em cada "galho florido" de verdade — k-médias nas faces do LOD0 (sorteadas pela área); o cartão fica
        # no centro do grupo, do tamanho do grupo, inclinado entre "para fora" e "para cima"
        import numpy as np
        me0 = src.data; npol = len(me0.polygons)
        cs = np.zeros(npol * 3); me0.polygons.foreach_get("center", cs); cs = cs.reshape(-1, 3)
        ar = np.zeros(npol); me0.polygons.foreach_get("area", ar)
        rng = np.random.default_rng(7 + i); idx = rng.choice(npol, size=min(20000, npol), replace=False, p=ar / ar.sum())
        X = cs[idx]; K = c["km"]; C = X[rng.choice(len(X), K, replace=False)].copy()
        for it in range(25):
            lab = ((X[:, None, :] - C[None, :, :]) ** 2).sum(-1).argmin(1)
            for k in range(K):
                m = lab == k
                if m.any(): C[k] = X[m].mean(0)
        for k in range(K):
            m = lab == k
            if m.sum() < 5: continue
            cw = mw @ Vector(C[k]); o2 = cw - ctr
            dv = (Vector((o2.x / semi.x, o2.y / semi.y, 0)) * c.get("kmo", 1.0) + Vector((0, 0, 1))).normalized()
            ext = float(np.sqrt(np.percentile(((X[m] - C[k]) ** 2).sum(1), 85)))
            cards.append((cw, dv, False, ext))
            if c.get("cruz"):   # par cruzado: um em pé (de lado se vê) e um deitado (de cima se vê)
                hz = Vector((o2.x, o2.y, 0))
                if hz.length < 0.05: hz = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0))
                hz.normalize(); hz = (Quaternion(Vector((0, 0, 1)), float(rng.uniform(-0.8, 0.8))) @ hz)
                cards.append((cw, (hz + Vector((0, 0, 0.25))).normalized(), False, ext))
    for dirv in ([] if c.get("km") else fib(c["ext"] * 2)):
        if len(cards) >= c["ext"]: break
        aim = ctr + Vector((rnd.uniform(-.1, .1) * semi.x, rnd.uniform(-.1, .1) * semi.y, 0))
        ok, loc, nor, idx = src.ray_cast(inv @ (aim + dirv * 6), (inv.to_3x3() @ -dirv).normalized())
        tent += 1
        if not ok: continue
        p = mw @ loc
        q = p - ctr
        if (q.x / semi.x) ** 2 + (q.y / semi.y) ** 2 + (q.z / semi.z) ** 2 > 1.1: continue   # folha solta longe da copa
        if any((p - q2).length < c["s"] * c["esp"] for q2, _, _ in cards): continue
        cards.append((p - dirv * c["ins"], dirv, False))
    for k in range(0 if c.get("km") else c["anel"]):   # anel de baixo: a copa desce até perto do chão, como no original
        a = 2 * math.pi * k / c["anel"] + rnd.uniform(-.1, .1)
        dv = Vector((math.cos(a), math.sin(a), -0.15)).normalized()
        p = Vector((ctr.x + math.cos(a) * semi.x * c.get("anelr", 0.88), ctr.y + math.sin(a) * semi.y * c.get("anelr", 0.88), lo.z + (hi.z - lo.z) * c["anelz"]))
        cards.append((p, dv, False))
    for k in range(c["inn"]):
        dv = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(0.0, 1))).normalized()
        p = ctr + Vector((dv.x * semi.x * 0.55, dv.y * semi.y * 0.55, dv.z * semi.z * 0.45)); cards.append((p, dv, True))
    s = c["s"]
    for card in cards:
        p, dv, inner = card[:3]; ext = card[3] if len(card) > 3 else None
        nrm = dv.copy(); ax = nrm.orthogonal().normalized(); nrm = (Quaternion(ax, math.radians(rnd.uniform(-20, 20))) @ nrm).normalized()
        lateral = abs(dv.z) < c["topz"]
        up = Vector((0, 0, 1)) if abs(nrm.z) < 0.9 else Vector((0, 1, 0))
        u = up.cross(nrm).normalized(); v = nrm.cross(u).normalized()
        rot = Quaternion(nrm, math.radians(rnd.uniform(-15, 15)) if lateral else rnd.uniform(0, 6.283))
        u = rot @ u; v = rot @ v
        h = s * (1.25 if inner else rnd.uniform(0.85, 1.15)) / 2
        if ext is not None: h = min(max(ext * 0.8, s * 0.22), s * 0.45)
        alc = h * (abs(u.z) + abs(v.z))
        if p.z - alc < 0.0:   # nada entra no chão: o tufo de baixo fica menor e encosta no chão
            h = max(s * 0.2, h * max(0.3, p.z / max(alc, 1e-3))); alc = h * (abs(u.z) + abs(v.z))
            if p.z - alc < 0.0: p = p + Vector((0, 0, -(p.z - alc) + 0.005))
        # topo: o cartão não passa da copa do original (elipsoide da caixa), senão vira "tufo espetado"
        dx = (p.x - ctr.x) / semi.x; dy = (p.y - ctr.y) / semi.y
        zmax = ctr.z + semi.z * math.sqrt(max(0.0, 1 - dx * dx - dy * dy))
        if p.z + alc > zmax + 0.04: p = p - Vector((0, 0, p.z + alc - zmax - 0.04))
        tile = 3 if not lateral else rnd.randrange(3)
        tu, tv = (tile % 2) * 0.5, 0.5 - (tile // 2) * 0.5
        vs = [bm.verts.new(p + (-u - v) * h - base), bm.verts.new(p + (u - v) * h - base), bm.verts.new(p + (u + v) * h - base), bm.verts.new(p + (-u + v) * h - base)]
        f = bm.faces.new(vs); f.material_index = 0
        for lp, (a, b2) in zip(f.loops, [(0, 0), (1, 0), (1, 1), (0, 1)]): lp[uvl].uv = (tu + a * 0.5, tv + b2 * 0.5)
    for g in range(c["gal"]):
        a = 2 * math.pi * g / c["gal"] + rnd.uniform(-.3, .3)
        b0 = Vector((math.cos(a) * 0.05, math.sin(a) * 0.05, 0)); top = Vector((math.cos(a) * semi.x * 0.35, math.sin(a) * semi.y * 0.35, lo.z + semi.z * 0.9))
        r0, r1 = 0.035, 0.015; ring0 = []; ring1 = []
        axis = (top - b0).normalized(); uu = axis.orthogonal().normalized(); vv = axis.cross(uu)
        for k in range(5):
            t = 2 * math.pi * k / 5; d = uu * math.cos(t) + vv * math.sin(t)
            ring0.append(bm.verts.new(b0 + d * r0)); ring1.append(bm.verts.new(top + d * r1))
        for k in range(5):
            f = bm.faces.new([ring0[k], ring0[(k + 1) % 5], ring1[(k + 1) % 5], ring1[k]]); f.material_index = 1
            for lp, (a2, b2) in zip(f.loops, [(k / 5, 0), ((k + 1) / 5, 0), ((k + 1) / 5, 2), (k / 5, 2)]): lp[uvl].uv = (a2, b2)
    me = bpy.data.meshes.new(n + "_LowPoly"); bm.to_mesh(me); bm.free()
    me.materials.append(mat_folhas(n)); me.materials.append(mat_casca())
    cl = ctr - base; pn = [None] * len(me.loops)
    for poly in me.polygons:
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if poly.material_index == 0:
                d = Vector(((co.x - cl.x) / semi.x, (co.y - cl.y) / semi.y, (co.z - cl.z) / semi.z)); d.z += c["zb"]
                pn[li] = d.normalized()
            else:
                pn[li] = poly.normal.copy()
    me.normals_split_custom_set(pn)
    col = bpy.data.collections.get("LOWPOLY") or bpy.data.collections.new("LOWPOLY")
    if col.name not in [x.name for x in bpy.context.scene.collection.children]: bpy.context.scene.collection.children.link(col)
    old = bpy.data.objects.get(n + "_LowPoly")
    if old:
        om = old.data; bpy.data.objects.remove(old); bpy.data.meshes.remove(om)
        me.name = n + "_LowPoly"
    ob = bpy.data.objects.new(n + "_LowPoly", me); col.objects.link(ob); ob.location = (base.x, 4.0, 0)
    return sum(len(p.vertices) - 2 for p in me.polygons)


TRI = {n: construir(n, i) for i, n in enumerate(CFG)}
