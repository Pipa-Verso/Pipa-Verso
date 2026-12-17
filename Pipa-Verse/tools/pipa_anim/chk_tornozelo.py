import bpy, math
from mathutils import Quaternion
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions[globals().get("ACAO", "guardar_pipa")]
W = G.matrix_world; pb = G.pose.bones
# referência: no repouso (pé no chão, canela em pé) o ângulo canela-pé é o neutro
G.animation_data.action, a = None, G.animation_data.action
for b in pb: b.matrix_basis.identity()
bpy.context.view_layer.update()
def ang(l):
    c = (W @ pb[l + "Foot"].head - W @ pb[l + "Leg"].head).normalized(); f = (W @ pb[l + "ToeBase"].head - W @ pb[l + "Foot"].head).normalized()
    return math.degrees(c.angle(f))
n0 = {l: ang(l) for l in ("Left", "Right")}
G.animation_data.action = a
for fr in range(0, 45, 2):
    sc.frame_set(fr)
    print(fr, " ".join(f"{l[0]} {n0[l] - ang(l):+.0f}°" for l in ("Left", "Right")), "(- = ponta do pé para cima, + = para baixo)")
