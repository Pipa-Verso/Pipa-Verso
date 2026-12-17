import bpy, math
from mathutils import Vector
sc = bpy.context.scene
pm = bpy.data.objects["Pipa_modelo"]; me = pm.data
xs=[v.co for v in me.vertices]
mn = Vector((min(v.x for v in xs),min(v.y for v in xs),min(v.z for v in xs))); mx = Vector((max(v.x for v in xs),max(v.y for v in xs),max(v.z for v in xs)))
print("Pipa_modelo verts", len(xs), "min", tuple(round(c,4) for c in mn), "max", tuple(round(c,4) for c in mx), "mesh", me.name, "users", me.users)
for nome, armn, osso, f1 in (("Pipa_boca_cur","cur_pipa_gamerig","DEF-jaw",159),("Pipa_mao_morador","Genies","RightHand",91)):
    ob = bpy.data.objects[nome]; arm = bpy.data.objects[armn]
    print(nome, "mesh", ob.data.name, "rot_mode", ob.rotation_mode, "arm rot", tuple(round(c,4) for c in arm.matrix_world.to_euler()))
    rel0=None; dmax=0; amax=0
    for f in range(0, f1+1, 1):
        sc.frame_set(f)
        R = (arm.matrix_world @ arm.pose.bones[osso].matrix).inverted() @ ob.matrix_world
        if rel0 is None: rel0 = R
        d = (R.translation - rel0.translation).length; a = math.degrees(R.to_quaternion().rotation_difference(rel0.to_quaternion()).angle)
        dmax=max(dmax,d); amax=max(amax,a)
    print("  rel ao osso", osso, "var max pos mm", round(dmax*1000,3), "ang", round(amax,3))
g = bpy.data.objects["Genies"]
print("Genies hips rest z", round((g.matrix_world @ g.data.bones["Hips"].head_local).z,4), "bones", [b.name for b in g.data.bones][:12])
c = bpy.data.objects["cur_gamerig"]
print("cur roots", [b.name for b in c.data.bones if b.parent is None])
print("cur sample", [(b.name, b.parent.name if b.parent else None) for b in c.data.bones][:20])
sc.frame_set(0)
