import bpy
col = bpy.data.collections["Jaguar"]; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; sc = bpy.context.scene
print("armadura escala", tuple(round(x, 4) for x in arm.matrix_world.to_scale()), "pai", arm.parent.name if arm.parent else None)
sc.frame_set(288); bpy.context.view_layer.update()
for n in ("Head_M_013", "R_UpBlink2_JNT_092", "R_UpBlinkBase2_JNT_091", "EyeBlink_R_084"):
    pb = arm.pose.bones[n]; b = pb.bone
    print(n, "pai", b.parent.name if b.parent else None, "| rep head", tuple(round(x, 3) for x in b.head_local), "| pose head", tuple(round(x, 3) for x in pb.head), "| loc", tuple(round(x, 3) for x in pb.location), "rot", tuple(round(x, 3) for x in pb.rotation_quaternion), "esc", tuple(round(x, 3) for x in pb.scale))
