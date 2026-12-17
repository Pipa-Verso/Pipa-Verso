import bpy
G = bpy.data.objects["Genies"]; c = bpy.data.objects["carretel_manivela"]
print(G.animation_data.action.name, c.animation_data.action.name, bpy.context.scene.frame_start, bpy.context.scene.frame_end)
bpy.context.scene.frame_set(0)
bpy.ops.wm.save_mainfile()
print("salvo", bpy.data.filepath)
