import bpy, os
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\tools\energia\fotos"; os.makedirs(P, exist_ok=True)
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; rv = sp.region_3d; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
rv.view_perspective = 'PERSP'
def foto(nome, loc, dist, d):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(P, nome))
foto("m_geral.png", (302, 300, 5), 16, (0.6, -0.8, 0.15))
foto("m_topo.png", (302, 300, 8.4), 4.5, (0.7, -0.6, 0.3))
foto("m_topo2.png", (302, 300, 8.4), 4.5, (-0.7, 0.6, 0.2))
