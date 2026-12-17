import bpy, os
from mathutils import Vector, Quaternion
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
def foto(nome, loc, dist):
    rv.view_perspective = 'ORTHO'; rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Quaternion((1, 0, 0, 0))
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\malha", nome))
foto("s_geral.png", (397, 214, 0), 1150)
foto("s_praca.png", (771, 40, 0), 520)
foto("s_parque.png", (778, 354, 0), 520)
foto("s_oeste.png", (0, 230, 0), 620)
sp.overlay.show_overlays = True; rv.view_location = Vector((397, 214, 0)); rv.view_distance = 1150
