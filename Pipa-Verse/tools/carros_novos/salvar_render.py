import bpy, os
p = os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", "tools", "carros_novos", "emblema_previa.png")
p = os.path.abspath(p)
bpy.data.images["Render Result"].save_render(p)
print(p, os.path.exists(p), bpy.context.scene.render.filepath)
