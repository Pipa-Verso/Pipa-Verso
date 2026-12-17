ACAO="guarda_andar_tras"; LADO="Right"; JANELAS=[(0,2),(8,16)]
# Dedos do pé apoiado nunca dentro do chão: dobra o ToeBase p/ cima (na base dos dedos) só o necessário, curva suave no tempo.
# Globais: ACAO, LADO ("Right"/"Left"), JANELAS [(q0,q1)] (pé apoiado). Lei: dobra total dos dedos ≤ 40°.
import bpy, math, numpy as np
from mathutils import Quaternion, Vector, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; ad = G.animation_data; ad.use_nla = False; ad.action = bpy.data.actions[ACAO]
C = bpy.data.objects["Default"]; Mc = np.array(C.matrix_world); Z0 = G.matrix_world.translation.z; W = G.matrix_world
GRP = {g.index: g.name for g in C.vertex_groups}; DONO = np.array([GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in C.data.vertices])
mask = np.char.startswith(DONO, LADO + "ToeBase")
pb = G.pose.bones[LADO + "ToeBase"]
_bf, _bt = G.data.bones[LADO + "Foot"], G.data.bones[LADO + "ToeBase"]
_R0 = math.degrees((_bt.head_local - _bf.head_local).angle(_bt.tail_local - _bt.head_local))
def dobra():                                                    # dobra atual dos dedos em relação ao repouso (graus)
    f_ = (W @ pb.head) - (W @ G.pose.bones[LADO + "Foot"].head); t_ = (W @ pb.tail) - (W @ pb.head); return abs(math.degrees(f_.angle(t_)) - _R0)
LIM = globals().get("LIM_DEDOS", 40.0)
def toe_min():
    dg = bpy.context.evaluated_depsgraph_get(); ev = C.evaluated_get(dg); me = ev.to_mesh(); a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", a); ev.to_mesh_clear(); a = a.reshape(-1, 3) @ Mc[:3, :3].T + Mc[:3, 3]; return float(a[mask, 2].min()) - Z0
def girar(ang):
    Mw = W @ pb.matrix; h = Mw.translation.copy(); d = (W @ pb.tail) - h; ax = d.cross(Vector((0, 0, 1))).normalized()
    R = Quaternion(ax, math.radians(ang)).to_matrix().to_4x4()
    pb.matrix = W.inverted() @ (Matrix.Translation(h) @ R @ Matrix.Translation(-h) @ Mw); bpy.context.view_layer.update()
fs = [f for a, b in JANELAS for f in range(a, b + 1)]; ang = {}
for f in fs:
    sc.frame_set(f); base = pb.matrix_basis.copy(); m0 = toe_min(); best = 0.0
    if m0 < 0.0:
        sgn = 1.0
        girar(2.0); m1 = toe_min(); pb.matrix_basis = base; bpy.context.view_layer.update()
        if m1 < m0: sgn = -1.0
        for k in range(1, 61):
            pb.matrix_basis = base; bpy.context.view_layer.update(); girar(sgn * k * 0.5)
            if dobra() > LIM: best = sgn * (k - 1) * 0.5; break       # lei: dedos dobram no máximo 40°
            if toe_min() >= 0.0: best = sgn * k * 0.5; break
        else: best = sgn * 30.0
    pb.matrix_basis = base; bpy.context.view_layer.update(); ang[f] = best
n = len(fs); v = [ang[f] for f in fs]
v = [max(v[max(0, i - 1):i + 2], key=abs) for i in range(n)]
v = [sum(v[max(0, i - 1):i + 2]) / len(v[max(0, i - 1):i + 2]) for i in range(n)]
for i, f in enumerate(fs):
    sc.frame_set(f)
    if abs(v[i]) > 0.01:
        girar(v[i]); pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
print(ACAO, LADO, "dedos dobrados (graus):", {f: round(v[i], 1) for i, f in enumerate(fs) if abs(v[i]) > 0.01})
