import bpy
bpy.context.scene.frame_set(0)
bpy.ops.wm.save_as_mainfile(filepath=r"D:/Pipa Verse/Pipa-Verse/tools/loja/poses/pose_segurar_bau_ESCALA55_PARA_APROVAR.blend")
print(bpy.data.filepath)
