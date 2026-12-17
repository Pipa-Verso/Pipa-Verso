import bpy
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
rv.view_perspective = 'ORTHO'; rv.view_rotation = Quaternion((1, 0, 0, 0))
s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = 1920, 1920
for nome, loc, dist in [("centro", (371, 371), 470), ("c_no", (240, 470), 150), ("c_ne", (502, 470), 150), ("c_so", (240, 270), 150), ("c_se", (502, 270), 150), ("m_o", (205, 406), 90), ("m_n", (369, 536), 90), ("m_s", (369, 206), 90), ("m_l", (537, 406), 90)]:
    rv.view_location = Vector((*loc, 0)); rv.view_distance = dist
    s.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\malha\qa\{nome}.png"
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
