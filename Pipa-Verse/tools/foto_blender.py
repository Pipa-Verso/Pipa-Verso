# Foto do viewport do Blender aberto (sem roubar foco): render OpenGL da vista atual -> tools/fila_blender/foto.png
import bpy, os
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
r = [x for x in a.regions if x.type == 'WINDOW'][0]
with bpy.context.temp_override(window=w, area=a, region=r):
    bpy.ops.render.opengl(view_context=True)
cam = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\fila_blender", "foto.png")
bpy.data.images["Render Result"].save_render(cam)
print("foto", cam)
