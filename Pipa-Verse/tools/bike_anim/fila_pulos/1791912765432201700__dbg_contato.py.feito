# onde fica o vértice do corpo mais perto das peças "Pedal.001" (descer q9) e "Frameset" (subir q12): posição e osso dono
import bpy
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; BR = bpy.data.objects["BMX_Azul"]; C = bpy.data.objects["Default"]
GRP = {gr.index: gr.name for gr in C.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices]
for acao, fr, peca in (("bmx_descer_meio_fio", 9, "Pedal.001"), ("bmx_subir_meio_fio", 12, "Frameset")):
    G.animation_data.action = bpy.data.actions[acao]; BR.animation_data.action = bpy.data.actions[acao + "_bike"]
    sc.frame_set(fr); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    o = bpy.data.objects[peca]; m = o.evaluated_get(dg).to_mesh()
    vsb = [o.matrix_world @ v.co for v in m.vertices]; arv = BVHTree.FromPolygons(vsb, [tuple(p.vertices) for p in m.polygons]); o.evaluated_get(dg).to_mesh_clear()
    mc = C.evaluated_get(dg).to_mesh(); vw = [C.matrix_world @ v.co for v in mc.vertices]; C.evaluated_get(dg).to_mesh_clear()
    best = (9, None)
    for i, p in enumerate(vw):
        r = arv.find_nearest(p, 0.05)
        if r[0] is not None and r[3] < best[0]: best = (r[3], i)
    i = best[1]; bb = [min(v.z for v in vsb), max(v.z for v in vsb)]
    print(f"{acao} q{fr} {peca}: dist {best[0]*1000:.1f} mm, vértice {i} dono {DONO[i]} em {tuple(round(c,3) for c in vw[i])}; peça z {bb[0]:.3f}..{bb[1]:.3f}; hips {tuple(round(c,3) for c in (G.matrix_world @ G.pose.bones['Hips'].head))}")
G.animation_data.action = None
