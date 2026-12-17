ACAO="guarda_andar_tras"; Q0=0; Q1=16; EXCETO=("LeftHand","RightHand")
# Sobe o quadril (e o corpo junto) só o necessário p/ nada entrar no chão em [Q0,Q1] (medido na MALHA da ação), curva suave.
# Globais: ACAO, Q0, Q1, EXCETO (prefixos de grupos ignorados, ex. mãos em contato próprio)
import bpy, numpy as np
from mathutils import Matrix, Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False; ad.action = bpy.data.actions[ACAO]
C = bpy.data.objects["Default"]; M = np.array(C.matrix_world); Z0 = G.matrix_world.translation.z
GRP = {g.index: g.name for g in C.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices]
mask = np.array([not d.startswith(EXCETO) for d in DONO])
need = {}
for f in range(Q0 - 3, Q1 + 4):
    sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); ev = C.evaluated_get(dg); me = ev.to_mesh()
    a = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", a); ev.to_mesh_clear(); a = a.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    need[f] = max(0.0, Z0 - float(a[mask, 2].min()) + 0.0003)
fs = sorted(need); d = {f: max(need[g] for g in fs if abs(g - f) <= 2) for f in fs}
for _ in range(2): d = {f: sum(d[g] for g in fs if abs(g - f) <= 2) / len([g for g in fs if abs(g - f) <= 2]) for f in fs}
d = {f: max(d[f], need[f]) for f in fs}
pb = G.pose.bones["Hips"]
for f in fs:
    if d[f] < 0.0002: continue
    sc.frame_set(f); Mw = G.matrix_world @ pb.matrix; Mw = Matrix.Translation(Vector((0, 0, d[f]))) @ Mw
    pb.matrix = G.matrix_world.inverted() @ Mw; bpy.context.view_layer.update(); pb.keyframe_insert("location", frame=f)
print("quadril subiu (mm):", {f: round(d[f] * 1000, 1) for f in fs if d[f] >= 0.0002})
