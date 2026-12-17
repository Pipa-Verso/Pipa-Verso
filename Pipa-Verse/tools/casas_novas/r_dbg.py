import bpy, os
c = bpy.context.scene
print(c.render.engine, c.camera, c.render.filepath, c.render.image_settings.file_format)
c.render.filepath = r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\fotos\teste.png"
r = bpy.ops.render.opengl(write_still=True)
print(r, os.path.exists(c.render.filepath))
img = bpy.data.images.get("Render Result"); print(img.size[:] if img else None)
