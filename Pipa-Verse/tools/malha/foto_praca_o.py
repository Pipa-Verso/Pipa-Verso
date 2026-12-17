import bpy, os
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
rv.view_perspective = 'ORTHO'; rv.view_location = Vector((575, 30, 0)); rv.view_distance = 330; rv.view_rotation = Quaternion((1, 0, 0, 0))
with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
bpy.data.images["Render Result"].save_render(r"D:\Pipa Verse\Pipa-Verse\tools\malha\n_praca_oeste.png")
sp.overlay.show_overlays = True
