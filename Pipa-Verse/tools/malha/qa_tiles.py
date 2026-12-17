import bpy, os
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; rv.view_perspective = 'ORTHO'; rv.view_rotation = Quaternion((1, 0, 0, 0))
os.makedirs(r"D:\Pipa Verse\Pipa-Verse\tools\malha\qa", exist_ok=True)
xs = [-110, 290, 690, 940]; ys = [-60, 190, 440]
for j, y in enumerate(ys):
    for i, x in enumerate(xs):
        rv.view_location = Vector((x, y, 0)); rv.view_distance = 330
        with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\malha\qa", f"t_{j}_{i}.png"))
sp.overlay.show_overlays = True; rv.view_location = Vector((397, 214, 0)); rv.view_distance = 1150
