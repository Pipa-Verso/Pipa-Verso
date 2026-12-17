# Emenda: os primeiros N quadros da ação B partem exatamente da pose do quadro FA da ação A (mistura suave das rotações/posições locais).
import bpy
from mathutils import Quaternion, Vector
arm = bpy.data.objects[globals().get("ARM", "Onca_rig")]; sc = bpy.context.scene
A = globals().get("A", "on_parado_APROVADA"); FA = globals().get("FA", 0); B = globals().get("B", "on_deitar"); N = globals().get("N", 10)
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def local(ac, f):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(f); bpy.context.view_layer.update()
    return {pb.name: (pb.rotation_quaternion.copy(), pb.location.copy()) for pb in arm.pose.bones}
P0 = local(A, FA); arm.animation_data.action = bpy.data.actions[B]
for f in range(0, N + 1):
    Lb = local(B, f); w = ss(f / N)
    for pb in arm.pose.bones:
        qa, la = P0[pb.name]; qb, lb = Lb[pb.name]
        if qa.dot(qb) < 0: qa = -qa
        pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = qa.slerp(qb, w); pb.location = la.lerp(lb, w)
        pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
bpy.ops.wm.save_mainfile(); print("emenda", A, FA, "→", B, N, "q")
