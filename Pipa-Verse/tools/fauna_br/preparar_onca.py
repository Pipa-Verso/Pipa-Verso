# Onça: malha + olhos avaliados no quadro 0 (de pé, olhos no lugar) → objeto único "Onca" na coleção Onca_jogo, escala 3,2 (78 cm até o alto da cabeça), chão z=0.
import bpy, bmesh
from mathutils import Vector, Matrix
sc = bpy.context.scene; arm0 = bpy.data.objects["GLTF_created_0"]; g0 = bpy.data.objects["mesh_0"]; o43 = bpy.data.objects["Object_43"]
sc.frame_set(0); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
E = [(e.vertices[0], e.vertices[1], (g0.data.vertices[e.vertices[0]].co - g0.data.vertices[e.vertices[1]].co).length) for e in g0.data.edges]
me = g0.evaluated_get(dg).to_mesh(); rs = [(me.vertices[a].co - me.vertices[b].co).length / l0 for a, b, l0 in E if l0 > 1e-7]
print("quadro 0 vs repouso de bind: ruins", sum(1 for r in rs if r > 1.5 or r < 0.6), "máx", round(max(rs), 2), "mín", round(min(rs), 2)); g0.evaluated_get(dg).to_mesh_clear()
col = bpy.data.collections.get("Onca_jogo") or bpy.data.collections.new("Onca_jogo")
if col.name not in sc.collection.children: sc.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
partes = []
for src in (g0, o43):
    m = bpy.data.meshes.new_from_object(src.evaluated_get(dg)); m.transform(src.matrix_world); o = bpy.data.objects.new(src.name + "_c", m); col.objects.link(o); partes.append(o)
bpy.ops.object.select_all(action='DESELECT')
for o in partes: o.select_set(True)
bpy.context.view_layer.objects.active = partes[0]; bpy.ops.object.join(); g = bpy.context.active_object; g.name = "Onca"; g.data.name = "Onca"
bm = bmesh.new(); bm.from_mesh(g.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00002); bm.to_mesh(g.data); bm.free()
while len(g.data.uv_layers) > 1: g.data.uv_layers.remove(g.data.uv_layers[-1])
vs = [v.co for v in g.data.vertices]; zmin = min(v.z for v in vs); S = 3.2
pe = [v for v in vs if v.z < zmin + 0.008]; yc = (min(v.y for v in pe) + max(v.y for v in pe)) / 2; xc = (min(v.x for v in vs) + max(v.x for v in vs)) / 2
g.data.transform(Matrix.Scale(S, 4) @ Matrix.Translation(Vector((-xc, -yc, -zmin))))
vs = [v.co for v in g.data.vertices]
print("Onca:", len(vs), "vértices | tamanho", [round(max(v[i] for v in vs) - min(v[i] for v in vs), 3) for i in range(3)], "| focinho y", round(min(v.y for v in vs), 3), "| materiais", [m.name for m in g.data.materials])
for c in bpy.data.collections: c.hide_viewport = (c != col)
bpy.ops.wm.save_mainfile()
