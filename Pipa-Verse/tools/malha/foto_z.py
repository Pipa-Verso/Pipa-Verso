import bpy
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
rv.view_perspective = 'ORTHO'; rv.view_rotation = Quaternion((1, 0, 0, 0))
s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = 1920, 1920
for nome, loc, dist in [("z_borda", (539, 300), 25)]:
    rv.view_location = Vector((*loc, 0)); rv.view_distance = dist
    s.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\malha\qa\{nome}.png"
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
