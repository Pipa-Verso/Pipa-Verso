import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; R = bpy.data.objects["BMX_Azul"]
O = G.matrix_world.translation.copy(); O.z = 0
print("O", tuple(round(c,3) for c in O), "R", tuple(round(c,3) for c in R.matrix_world.translation), "rot", tuple(R.rotation_euler))
a = G.animation_data.action; G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
W = G.matrix_world
for b in ("Hips","LeftUpLeg","LeftLeg","LeftFoot","LeftToeBase","Spine2","Neck","Head","LeftArm","LeftHand"):
    p = W @ G.pose.bones[b].head - O; print(b, tuple(round(c,3) for c in p))
G.animation_data.action = a
dg = bpy.context.evaluated_depsgraph_get()
for o in R.children:
    if o.type != "MESH": continue
    m = o.evaluated_get(dg).to_mesh(); vs = [R.matrix_world.inverted() @ (o.matrix_world @ v.co) for v in m.vertices]; o.evaluated_get(dg).to_mesh_clear()
    mn = Vector((min(v.x for v in vs),min(v.y for v in vs),min(v.z for v in vs))); mx = Vector((max(v.x for v in vs),max(v.y for v in vs),max(v.z for v in vs)))
    print(o.name, "min", tuple(round(c,3) for c in mn), "max", tuple(round(c,3) for c in mx))
    if o.name.startswith(("Frame","Body","Seat","Fork","Handle")) or "frame" in o.name.lower():
        for y in [i*0.05 for i in range(-14, 8)]:
            s = [v for v in vs if abs(v.y - y) < 0.025 and abs(v.x) < 0.1]
            if s: print("   y %+.2f zmax %.3f zmin %.3f" % (y, max(v.z for v in s), min(v.z for v in s)))
