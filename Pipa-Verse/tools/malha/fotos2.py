import bpy, os, json
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
def foto(nome, loc, dist, d=None):
    rv.view_perspective = 'ORTHO' if d is None else 'PERSP'; rv.view_location = Vector(loc); rv.view_distance = dist
    rv.view_rotation = Quaternion((1, 0, 0, 0)) if d is None else Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\malha", nome))
foto("n_geral.png", (397, 214, 0), 1150)
foto("n_rampa.png", (110, 500, 4), 140, (1, -0.6, 0.45))
foto("n_praca_borda.png", (770, -100, 0), 130)
foto("n_parque_borda.png", (600, 440, 0), 160)
sp.overlay.show_overlays = True; rv.view_perspective = 'ORTHO'; rv.view_location = Vector((397, 214, 0)); rv.view_distance = 1150; rv.view_rotation = Quaternion((1, 0, 0, 0))
