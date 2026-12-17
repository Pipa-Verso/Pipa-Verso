import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D': a.spaces.active.shading.type = 'SOLID'; a.spaces.active.shading.color_type = 'TEXTURE'
print("ok")
