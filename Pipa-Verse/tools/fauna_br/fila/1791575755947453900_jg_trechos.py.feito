import bpy, math
from mathutils import Quaternion
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
FONTE = [a for a in bpy.data.actions if a.name.startswith("skeleton #1") and a.name.endswith(".007")][0]
arm.animation_data.action = FONTE
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def local(f):
    sc.frame_set(f); bpy.context.view_layer.update()
    return {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy(), pb.scale.copy()) for pb in arm.pose.bones}
for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'
NEUTRO = local(0)
TRECHOS = {"jg_parado_a": (0, 112), "jg_espreguicar": (112, 236), "jg_parado_b": (236, 352)}
N = 14
dados = {nome: [local(f) for f in range(a, b + 1)] for nome, (a, b) in TRECHOS.items()}
for nome, quadros in dados.items():
    ac = bpy.data.actions.get(nome)
    if ac: bpy.data.actions.remove(ac)
    ac = bpy.data.actions.new(nome); arm.animation_data.action = ac; T = len(quadros) - 1
    for i, L in enumerate(quadros):
        w = min(ss(i / N), ss((T - i) / N))      # 0 nas pontas = pose neutra
        for pb in arm.pose.bones:
            qa, la, sa = NEUTRO[pb.name]; qb, lb, sb = L[pb.name]
            if qa.dot(qb) < 0: qb = -qb
            pb.rotation_quaternion = qa.slerp(qb, w); pb.location = la.lerp(lb, w); pb.scale = sa.lerp(sb, w)
            pb.keyframe_insert("rotation_quaternion", frame=i); pb.keyframe_insert("location", frame=i); pb.keyframe_insert("scale", frame=i)
    ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T
    print(nome, T, "q")
arm.animation_data.action = FONTE; bpy.ops.wm.save_mainfile()
