import bpy, math
from mathutils import Quaternion
arm = bpy.data.objects["Onca_rig"]; g = bpy.data.objects["Onca"]; sc = bpy.context.scene; AC = globals().get("AC", "on_deitar")
ac = bpy.data.actions[AC]; arm.animation_data.action = ac; T = int(ac.frame_end)
OSSOS = [f"rabo{i}" for i in range(1, 7)]
Q = {}
for f in range(T + 1):
    sc.frame_set(f); Q[f] = {n: arm.pose.bones[n].rotation_quaternion.copy() for n in OSSOS}
W = [math.exp(-(k / 2.5) ** 2) for k in range(-6, 7)]
dom = lambda v: g.vertex_groups[max(v.groups, key=lambda e: e.weight).group].name if v.groups else ""
RAB = [v.index for v in g.data.vertices if dom(v).startswith("rabo")]
for f in range(T + 1):
    for n in OSSOS:
        acc = Quaternion((0, 0, 0, 0)); ref = Q[f][n]
        for k, w in zip(range(-6, 7), W):
            q = Q[min(T, max(0, f + k))][n]
            if q.dot(ref) < 0: q = -q
            acc = Quaternion([a + w * b for a, b in zip(acc, q)])
        acc.normalize(); pb = arm.pose.bones[n]; pb.rotation_quaternion = acc; pb.keyframe_insert("rotation_quaternion", frame=f)
zm = 1
for f in range(T + 1):
    sc.frame_set(f); bpy.context.view_layer.update(); me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    zm = min(zm, min(me.vertices[i].co.z for i in RAB)); g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
bpy.ops.wm.save_mainfile(); print("rabo suavizado", AC, "| rabo mais baixo", round(zm * 1000, 1), "mm")
