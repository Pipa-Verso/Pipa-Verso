# Onça deitada de lado em loop (on_de_lado, 144 q): respira, cabeça olha em volta (no mundo), orelhas, ponta do rabo.
import bpy, math
from mathutils import Vector, Quaternion
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\lzG.py", encoding="utf-8").read())
Z = Vector((0, 0, 1))
def ss(t): t = max(0, min(1, t)); return t * t * (3 - 2 * t)
def chave(f):
    for pb in arm.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f)
a = bpy.data.actions.get("on_de_lado")
if a: bpy.data.actions.remove(a)
ac3 = bpy.data.actions.new("on_de_lado"); arm.animation_data.action = ac3
TS = 144; SIN_RB = globals().get("SIN_RB", -1)
TRL = [(0, 0), (20, 0), (40, 28), (62, 28), (78, 0), (96, -22), (114, -22), (130, 0), (144, 0)]
def yawt(f):
    for (f0, y0), (f1, y1) in zip(TRL, TRL[1:]):
        if f0 <= f <= f1: return y0 + (y1 - y0) * ss((f - f0) / max(1, f1 - f0))
    return 0
base_ym = PR.get("YAW_M", 0)
for f in range(TS + 1):
    fase = f / TS; r = math.sin(2 * math.pi * 4 * fase)
    pose_lado(1.0, {"YAW_M": base_ym + yawt(f), "CAB_EL": PR["CAB_EL"] + 3 * math.sin(2 * math.pi * 2 * fase)})
    P = arm.pose.bones
    P["torax"].rotation_quaternion = Quaternion(Vector((1, 0, 0)), math.radians(0.8 * r)) @ P["torax"].rotation_quaternion
    tw = 8 * math.sin(2 * math.pi * 3 * fase) ** 9
    for ln, s_ in (("E", 1), ("D", -1)):
        P[f"orelha.{ln}"].rotation_quaternion = Quaternion(Vector((0, 1, 0)), math.radians(s_ * (tw + max(0, -s_ * yawt(f)) / 28 * 25)))
    for i in (5, 6):
        P[f"rabo{i}"].rotation_quaternion = Quaternion(Z, math.radians(SIN_RB * 10 * math.sin(2 * math.pi * 3 * fase) ** 2 * (0.6 if i == 5 else 1))) @ P[f"rabo{i}"].rotation_quaternion
    bpy.context.view_layer.update(); chave(f)
ac3.use_fake_user = True; ac3.use_frame_range = True; ac3.frame_start = 0; ac3.frame_end = TS - 1; ac3.use_cyclic = True
bpy.ops.wm.save_mainfile(); print("on_de_lado ok")
