import bpy, os, math, bmesh
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\prep_biblioteca2.py", encoding="utf-8").read().split("# ---- árvores")[0], "prep", "exec"))
L = r"D:\Pipa Verse\Pipa-Verse\Elementos Lojas"
sc = bpy.context.scene
# cesto quadrado: importa, decima para ~8 mil faces
me = importa_unico(os.path.join(L, "Loja de pipas", "cesto quadrado.glb"), "Movel_cesto_quadrado", 0.45)
tmp = bpy.data.objects.new("tmp_dec", me); sc.collection.objects.link(tmp)
antes = len(me.polygons); md = tmp.modifiers.new("dec", 'DECIMATE'); md.ratio = 8000 / antes
bpy.context.view_layer.update(); ev = tmp.evaluated_get(bpy.context.evaluated_depsgraph_get())
novo = bpy.data.meshes.new_from_object(ev); bpy.data.objects.remove(tmp, do_unlink=True)
bm = bmesh.new(); bm.from_mesh(novo); bm.to_mesh(me); bm.free(); bpy.data.meshes.remove(novo)
print("cesto quadrado", antes, "->", len(me.polygons))
# busto de costura (manequim de loja): base de madeira, haste de metal, tronco em tecido
def mat(nome, cor, r):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = r
    m.diffuse_color = (*cor, 1); return m
V, F, MI = [], [], []
def anel(r, z, n, sx=1.0, sy=1.0):
    k = len(V); V.extend((r * sx * math.cos(2 * math.pi * i / n), r * sy * math.sin(2 * math.pi * i / n), z) for i in range(n)); return k
def tubo(perfil, n, mi, sx=1.0, sy=1.0, fecha=True):
    ks = [anel(r, z, n, sx, sy) for r, z in perfil]
    for a, b in zip(ks[:-1], ks[1:]):
        for i in range(n):
            j = (i + 1) % n; F.append((a + i, a + j, b + j, b + i)); MI.append(mi)
    if fecha:
        F.append(tuple(range(ks[-1], ks[-1] + n))); MI.append(mi)
        F.append(tuple(reversed(range(ks[0], ks[0] + n)))); MI.append(mi)
tubo([(0.22, 0.0), (0.22, 0.035), (0.2, 0.045)], 24, 0)                                   # base
tubo([(0.015, 0.045), (0.015, 1.0)], 10, 1)                                                # haste
corpo = [(0.02, 1.0), (0.13, 1.03), (0.17, 1.10), (0.165, 1.22), (0.145, 1.32), (0.15, 1.40), (0.17, 1.48), (0.175, 1.55), (0.15, 1.60), (0.08, 1.63), (0.05, 1.66), (0.05, 1.72), (0.035, 1.75)]
tubo(corpo, 28, 2, 1.0, 0.72)
me = bpy.data.meshes.get("Movel_busto") or bpy.data.meshes.new("Movel_busto"); me.clear_geometry()
me.from_pydata(V, [], F); me.materials.clear()
for m in (mat("Busto_madeira", (0.35, 0.22, 0.12), 0.6), mat("Busto_metal", (0.6, 0.6, 0.62), 0.3), mat("Busto_tecido", (0.82, 0.74, 0.62), 0.9)): me.materials.append(m)
me.polygons.foreach_set("material_index", MI); me.validate(); me.update()
for p in me.polygons: p.use_smooth = True
if not [o for o in bpy.data.objects if o.data == me]:
    bpy.data.collections["Biblioteca_ref"].objects.link(bpy.data.objects.new("Ref_Movel_busto", me))
print("busto", len(me.polygons), "faces")
