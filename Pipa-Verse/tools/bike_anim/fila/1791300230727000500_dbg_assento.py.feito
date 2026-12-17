import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; C = bpy.data.objects["Default"]
O = bpy.data.objects["BMX_Azul"].matrix_world.translation.copy()
S = [o for o in bpy.data.objects["BMX_Azul"].children if o.name.startswith("Seat")][0]
sv = [S.matrix_world @ v.co - O for v in S.data.vertices]
print("selim y", round(min(v.y for v in sv), 3), "a", round(max(v.y for v in sv), 3), "topo z", round(max(v.z for v in sv), 3), "x", round(min(v.x for v in sv), 3), round(max(v.x for v in sv), 3))
gr = {g.index: g.name for g in C.vertex_groups}
for acao in ("pedalar_sentado_bmx", "pedalar_bmx_APROVADA"):
    G.animation_data.action = bpy.data.actions[acao]; sc.frame_set(0)
    dg = bpy.context.evaluated_depsgraph_get(); m = C.evaluated_get(dg).to_mesh(); M = C.matrix_world
    hips = [M @ v.co - O for v in m.vertices if v.groups and gr[max(v.groups, key=lambda x: x.weight).group].startswith(("Hips", "Spine"))]
    C.evaluated_get(dg).to_mesh_clear()
    baixo = min(hips, key=lambda p: p.z)
    sob = [p for p in hips if -0.07 < p.x < 0.07]
    print(acao, "osso Hips", tuple(round(c, 3) for c in (G.matrix_world @ G.pose.bones["Hips"].head - O)), "| ponto mais baixo da bacia", tuple(round(c, 3) for c in baixo),
          "| bacia no meio (|x|<7cm): y", round(min(p.y for p in sob), 3), "a", round(max(p.y for p in sob), 3), "z min", round(min(p.z for p in sob), 3))
