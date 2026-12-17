import bpy
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; pk = bpy.data.objects["pipa_pegar"]; KP = bpy.data.objects["pipa_planar"]
G.animation_data.action = bpy.data.actions["pegar_pipa"]; sc.frame_set(28)
a = {b.name: (G.matrix_world @ b.matrix).translation.copy() for b in G.pose.bones}
Kpk = pk.matrix_world.copy()
G.animation_data.action = bpy.data.actions["planar_APROVADA"]; sc.frame_set(15)
b = {bb.name: (G.matrix_world @ bb.matrix).translation.copy() for bb in G.pose.bones}
print("maior dif osso (mm):", max(((a[n] - b[n]).length * 1000, n) for n in a))
print("dif pipa:", (Kpk.translation - KP.matrix_world.translation).length, Kpk.to_quaternion().rotation_difference(KP.matrix_world.to_quaternion()).angle)
dg = bpy.context.evaluated_depsgraph_get(); m = pk.evaluated_get(dg).to_mesh()
print("shape mao valor", pk.data.shape_keys.key_blocks["mao"].value, "z max seda", max(v.co.z for v in m.vertices))
pk.evaluated_get(dg).to_mesh_clear()
print("z max seda aprovada", max(v.co.z for v in KP.data.vertices))
G.animation_data.action = bpy.data.actions["pegar_pipa"]
