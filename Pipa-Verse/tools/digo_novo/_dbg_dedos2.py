import bpy, numpy as np
R = bpy.data.objects["Digo_novo_rig"]; sc = bpy.context.scene
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions["digo_acenar_APROVADA"]; sc.frame_set(25)
def delta(n): pb = R.pose.bones[n]; return pb.matrix @ R.data.bones[n].matrix_local.inverted()
for L in ("Left", "Right"):
    dh = delta(f"{L}Hand")
    for n in (f"{L}HandIndex1", f"{L}HandIndex3", f"{L}HandThumb1"):
        d = delta(n); print(n, "diferença p/ mão:", round(float(np.abs(np.array(d) - np.array(dh)).max()), 5), "basis", [round(x, 3) for x in R.pose.bones[n].rotation_quaternion])
fc = [f.data_path for f in bpy.data.actions["digo_acenar_APROVADA"].fcurves] if hasattr(bpy.data.actions["digo_acenar_APROVADA"], "fcurves") else []
print("curvas com Index:", [p for p in fc if "Index" in p][:3], "total", len(fc))
for t in R.animation_data.nla_tracks: t.mute = False
