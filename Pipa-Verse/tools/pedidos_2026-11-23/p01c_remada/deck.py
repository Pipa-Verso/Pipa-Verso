import bpy
from mathutils import Vector
sc = bpy.context.scene; DECK = bpy.data.objects['Skating_Board']; G = bpy.data.objects['Genies']
dg = bpy.context.evaluated_depsgraph_get(); ev = DECK.evaluated_get(dg); me = ev.to_mesh(); M = DECK.matrix_world
vs = [M @ v.co for v in me.vertices]; ev.to_mesh_clear()
print("deck", len(vs), "x", min(v.x for v in vs), max(v.x for v in vs), "y", min(v.y for v in vs), max(v.y for v in vs), "z", min(v.z for v in vs), max(v.z for v in vs))
# largura por faixas de y e topo
for y0 in [47.6 + 0.05 * k for k in range(22)]:
    f = [v for v in vs if y0 <= v.y < y0 + 0.05]
    if f: print(round(y0, 2), "x", round(min(v.x for v in f), 3), round(max(v.x for v in f), 3), "ztop", round(max(v.z for v in f), 3))
for o in bpy.data.objects['Skate'].children_recursive:
    print(o.name, [round(c, 3) for c in o.matrix_world.translation])
lab = bpy.data.objects['_Nome_Anim']; print("label", lab.type, getattr(lab.data, 'body', None), tuple(lab.location))
a = bpy.data.actions['xl_remar_APROVADA']
print("slots", [s.name_display for s in a.slots], "layers", len(a.layers))
cb = a.layers[0].strips[0].channelbag(a.slots[0])
print("fcurves", len(cb.fcurves)); 
import collections
c = collections.Counter(fc.data_path.split('"')[1] if '"' in fc.data_path else fc.data_path for fc in cb.fcurves)
print(len(c), list(c.items())[:80])
fc = cb.fcurves[0]; print(fc.data_path, len(fc.keyframe_points), fc.keyframe_points[0].interpolation, [round(k.co[0]) for k in fc.keyframe_points][:10])
print("custom", {k: (v if not hasattr(v, 'to_list') else v.to_list()) for k, v in a.items()})
print("G constraints", [(pb.name, [c.type for c in pb.constraints]) for pb in G.pose.bones if pb.constraints][:20])
