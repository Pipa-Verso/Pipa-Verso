import bpy
print(bpy.data.filepath)
print([ (o.name,o.type, o.hide_get()) for o in bpy.data.objects][:80])
print(bpy.context.scene.frame_current, bpy.context.scene.frame_start, bpy.context.scene.frame_end)
G=bpy.data.objects["Genies"]; print(G.matrix_world)
