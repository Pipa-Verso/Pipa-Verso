import bpy, math
from mathutils import Vector
arm = bpy.data.objects["Object_5.001"]; rig = bpy.data.objects["chicken-rig"]
for n in ("Object_24.001","Object_25","Object_26","Object_27","Object_28","Object_29","Object_30"):
    o = bpy.data.objects[n]; tot = {}
    for v in o.data.vertices:
        for g in v.groups: nm = o.vertex_groups[g.group].name; tot[nm] = tot.get(nm, 0) + g.weight
    print(n, o.data.materials[0].name, {k: round(v) for k, v in sorted(tot.items(), key=lambda kv: -kv[1])})
def usar(nome):
    ac = bpy.data.actions[nome]
    for ob in (arm, rig): ob.animation_data.action = ac; ob.animation_data.action_slot = [s for s in ac.slots if s.name_display == ob.name][0]
for an in ("chicken-rig|idle","chicken-rig|pecking","chicken-rig|walking"):
    usar(an); ac = bpy.data.actions[an]; f0, f1 = map(int, ac.frame_range)
    base = {}; amp = {}; pos = []
    for f in range(f0, f1 + 1):
        bpy.context.scene.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); ae = arm.evaluated_get(dg)
        pos.append((ae.matrix_world @ ae.pose.bones["_rootJoint"].head).copy())
        for pb in ae.pose.bones:
            q = pb.matrix.to_quaternion()
            if pb.name not in base: base[pb.name] = q
            amp[pb.name] = max(amp.get(pb.name, 0), math.degrees(base[pb.name].rotation_difference(q).angle))
    print(an, "amplitudes:", {k: round(v) for k, v in amp.items() if v > 1})
    print("   rootJoint", tuple(round(x,1) for x in pos[0]), "->", tuple(round(x,1) for x in pos[-1]))
