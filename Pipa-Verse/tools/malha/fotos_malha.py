import bpy, os
from mathutils import Vector
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d
def foto(nome, loc, dist, d=(0, 0, 1), orto=True):
    rv.view_perspective = 'ORTHO' if orto else 'PERSP'; rv.view_location = Vector(loc); rv.view_distance = dist
    rv.view_rotation = __import__('mathutils').Quaternion((1, 0, 0, 0)) if tuple(d) == (0, 0, 1) else Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\malha", nome))
foto("m_geral.png", (397, 214, 0), 1150)
foto("m_rotatoria.png", (562, 188, 0), 110)
foto("m_ligacao.png", (562, 300, 0), 90)
foto("m_persp.png", (562, 188, 0), 120, (-0.5, -1, 0.7), False)
sp.overlay.show_overlays = True; rv.view_perspective = 'ORTHO'; rv.view_location = Vector((397, 214, 0)); rv.view_distance = 1150; rv.view_rotation = Vector((0, 0, 1)).to_track_quat('Z', 'Y')
