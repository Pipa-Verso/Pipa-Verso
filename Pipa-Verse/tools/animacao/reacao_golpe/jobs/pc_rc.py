ACAO="recoil"; LADO="Right"; QS=tuple(range(0,24)); MAXG=20.0
# Ponta do pé apoiado nunca dentro do chão: depois dos dedos (≤40°), gira o PÉ no tornozelo (ponta p/ cima, calcanhar desce) só o
# necessário, curva suave no tempo. Globais: ACAO, LADO, QS (quadros), MAXG (graus máx., padrão 20).
import bpy, math, numpy as np
from mathutils import Quaternion, Vector, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False; ad.action = bpy.data.actions[ACAO]; W = G.matrix_world
C = bpy.data.objects["Default"]; Mc = np.array(C.matrix_world); Z0 = W.translation.z
GRP = {g.index: g.name for g in C.vertex_groups}; DONO = np.array([GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices])
mask = np.char.startswith(DONO, LADO + "ToeBase") | np.char.startswith(DONO, LADO + "Foot")
pb = G.pose.bones[LADO + "Foot"]; MAXG = globals().get("MAXG", 20.0)
def pe_min():
    dg = bpy.context.evaluated_depsgraph_get(); ev = C.evaluated_get(dg); me = ev.to_mesh(); a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", a); ev.to_mesh_clear(); a = a.reshape(-1, 3) @ Mc[:3, :3].T + Mc[:3, 3]; return float(a[mask, 2].min()) - Z0
def girar(ang):
    Mw = W @ pb.matrix; h = Mw.translation.copy(); d = (W @ G.pose.bones[LADO + "ToeBase"].head) - h; d.z = 0.0
    ax = d.normalized().cross(Vector((0, 0, 1))).normalized()          # eixo lateral do pé (horizontal)
    pb.matrix = W.inverted() @ (Matrix.Translation(h) @ Quaternion(ax, math.radians(ang)).to_matrix().to_4x4() @ Matrix.Translation(-h) @ Mw)
    bpy.context.view_layer.update()
ang = {}
for f in QS:
    sc.frame_set(f); base = pb.matrix_basis.copy(); m0 = pe_min(); best = 0.0
    if m0 < -0.0005:
        girar(2.0); m1 = pe_min(); pb.matrix_basis = base; bpy.context.view_layer.update(); sgn = 1.0 if m1 > m0 else -1.0
        for k in range(1, int(MAXG * 2) + 1):
            pb.matrix_basis = base; bpy.context.view_layer.update(); girar(sgn * k * 0.5)
            if pe_min() >= 0.0: best = sgn * k * 0.5; break
        else: best = sgn * MAXG
    pb.matrix_basis = base; bpy.context.view_layer.update(); ang[f] = best
fs = list(QS); v = [ang[f] for f in fs]
v = [max(v[max(0, i - 1):i + 2], key=abs) for i in range(len(v))]
v = [sum(v[max(0, i - 1):i + 2]) / len(v[max(0, i - 1):i + 2]) for i in range(len(v))]
for i, f in enumerate(fs):
    sc.frame_set(f)
    if abs(v[i]) > 0.01:
        girar(v[i]); pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
print(ACAO, LADO, "pé girado no tornozelo (graus):", {f: round(v[i], 1) for i, f in enumerate(fs) if abs(v[i]) > 0.01})
