import bpy, os
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
for o in bpy.data.collections["Bairros_novos_ref"].objects: o.hide_set(o.name.startswith("Nome_"))
def foto(nome, loc, dist, d=None):
    rv.view_perspective = 'ORTHO' if d is None else 'PERSP'; rv.view_location = Vector(loc); rv.view_distance = dist
    rv.view_rotation = Quaternion((1, 0, 0, 0)) if d is None else Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\malha", nome))
foto("q_geral.png", (397, 214, 0), 1150)
foto("q_norte_laje.png", (-20, 500, 0), 330)
foto("q_persp.png", (-20, 480, 5), 300, (0.4, -1, 0.7))
for o in bpy.data.collections["Bairros_novos_ref"].objects: o.hide_set(False)
sp.overlay.show_overlays = True; rv.view_perspective = 'ORTHO'; rv.view_location = Vector((397, 214, 0)); rv.view_distance = 1150; rv.view_rotation = Quaternion((1, 0, 0, 0))
