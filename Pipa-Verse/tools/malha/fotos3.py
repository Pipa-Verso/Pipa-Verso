import bpy, os
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
[o.hide_set(o.name.startswith(("Bairro_", "Nome_"))) for o in bpy.data.collections["Bairros_novos_ref"].objects]
def foto(nome, loc, dist, d=None):
    rv.view_perspective = 'ORTHO' if d is None else 'PERSP'; rv.view_location = Vector(loc); rv.view_distance = dist
    rv.view_rotation = Quaternion((1, 0, 0, 0)) if d is None else Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\malha", nome))
foto("i_laje.png", (0, 330, 0), 420)
foto("i_laje_persp.png", (40, 330, 5), 260, (0.3, -1, 0.8))
foto("i_centro.png", (371, 480, 0), 200)
[o.hide_set(False) for o in bpy.data.collections["Bairros_novos_ref"].objects]; sp.overlay.show_overlays = True
