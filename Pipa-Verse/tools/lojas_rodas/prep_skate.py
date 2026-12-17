import bpy, bmesh, math
from mathutils import Matrix, Vector
fs = bpy.data.collections["_Fonte_Skate"]
arm = bpy.data.objects["SkateBoard"]
arm.scale = (2.2, 2.2, 2.2); arm.rotation_euler = (math.radians(90), 0, 0); arm.location = (0, 0, 0)
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()
for n in ("SK_Deck", "SK_Trucks", "SK_Roda"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
bm = bmesh.new()
src = bpy.data.objects["Skating_Board"]
me = bpy.data.meshes.new_from_object(src.evaluated_get(dg)); me.transform(src.matrix_world)
bm.from_mesh(me)
# separa por partes soltas
bm.verts.ensure_lookup_table()
vis = set(); partes = []
for v in bm.verts:
    if v in vis: continue
    pilha = [v]; grupo = []
    vis.add(v)
    while pilha:
        a = pilha.pop(); grupo.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b not in vis: vis.add(b); pilha.append(b)
    partes.append(grupo)
for i, g in enumerate(partes):
    xs = [v.co.x for v in g]; ys = [v.co.y for v in g]; zs = [v.co.z for v in g]
    print(i, len(g), "x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f" % (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)))
for w in ("Wheels2", "Wheels4", "Wheels5", "Wheels6"):
    o = bpy.data.objects[w]; e = o.evaluated_get(dg); m2 = bpy.data.meshes.new_from_object(e); m2.transform(o.matrix_world)
    xs = [v.co.x for v in m2.vertices]; ys = [v.co.y for v in m2.vertices]; zs = [v.co.z for v in m2.vertices]
    print(w, "x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f" % (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)))
m = src.data.materials[0]
for n in m.node_tree.nodes: print("node", n.type, n.name, getattr(getattr(n, "image", None), "filepath", ""))
