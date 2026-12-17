import bpy
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]; sc = bpy.context.scene; ac = bpy.data.actions["on_andar"]
def perfil():
    me = g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); out = []
    for y0 in [i / 10 for i in range(-7, 6)]:
        zs = [v.co.z for v in me.vertices if y0 - 0.03 < v.co.y < y0 + 0.03 and abs(v.co.x - 0.0095) < 0.03]
        out.append(round(max(zs) * 100, 1) if zs else None)
    g.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear(); return out
arm.animation_data.action = None
for pb in arm.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update(); print("y      ", [i / 10 for i in range(-7, 6)]); print("repouso", perfil())
arm.animation_data.action = ac
for q in (0, 8, 16):
    sc.frame_set(q); bpy.context.view_layer.update(); print(f"q{q:2d}    ", perfil())
for n in ("pelve", "lombar", "torax", "pescoco"):
    pb = arm.pose.bones[n]; b = arm.data.bones[n]
    print(n, "rep", tuple(round(x, 3) for x in b.head_local), "q16", tuple(round(x, 3) for x in pb.head))
