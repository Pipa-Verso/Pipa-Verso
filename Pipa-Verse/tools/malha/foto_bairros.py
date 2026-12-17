import bpy, sys
from mathutils import Vector, Quaternion, Euler
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
s = bpy.context.scene; s.render.resolution_x, s.render.resolution_y = 1920, 1920
VISTAS = __import__("json").load(open(r"D:\Pipa Verse\Pipa-Verse\tools\malha\vistas.json"))
for nome, loc, dist, rot in VISTAS:
    rv.view_location = Vector(loc); rv.view_distance = dist
    if rot is None: rv.view_perspective = 'ORTHO'; rv.view_rotation = Quaternion((1, 0, 0, 0))
    else: rv.view_perspective = 'PERSP'; rv.view_rotation = Euler(rot).to_quaternion()
    s.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\malha\qa\{nome}.png"
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
