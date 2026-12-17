# desloca o volante (referencial do motorista: frente = -Y) e mede a folga coxa/quadril x volante na pose dirigir (q0..60 de 10 em 10)
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
DY, DZ = globals().get("DY", -0.05), globals().get("DZ", 0.03)
bpy.app.driver_namespace["carro_motorista"] = "Chevette"
v = bpy.data.objects["Chevette_Volante"]
if "loc0" not in v: v["loc0"] = list(v.location)
v.location = Vector(v["loc0"]) + v.parent.matrix_world.to_3x3().inverted() @ Vector((0, DY, DZ))
bpy.context.view_layer.update()
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\dirigir.py", encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy})
G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; sc = bpy.context.scene
nomes = {g.index: g.name for g in CORPO.vertex_groups}
corpo = [x.index for x in CORPO.data.vertices if x.groups and "Hand" not in nomes[max(x.groups, key=lambda g: g.weight).group]]
dg = bpy.context.evaluated_depsgraph_get(); bv = BVHTree.FromObject(v, dg); Mi = v.matrix_world.inverted(); Ms = v.matrix_world.to_3x3()
G.animation_data.action = bpy.data.actions["dirigir_chevette"]
for t in G.animation_data.nla_tracks: t.mute = True
pior = 9
for q in range(0, 61, 10):
    sc.frame_set(q); dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh()
    for i in corpo:
        p = Mi @ (CORPO.matrix_world @ me.vertices[i].co)
        loc, n, idx, d = bv.find_nearest(p, 0.2)
        if loc is not None: pior = min(pior, (Ms @ (p - loc)).length)
    ev.to_mesh_clear()
for t in G.animation_data.nla_tracks: t.mute = False
print(f"volante deslocado dy={DY} dz={DZ}: menor folga corpo(sem mãos) x volante = {pior*1000:.0f} mm")
