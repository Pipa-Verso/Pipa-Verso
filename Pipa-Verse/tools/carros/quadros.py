import bpy, os
from mathutils import Vector
sc = bpy.context.scene
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
rv = a.spaces.active.region_3d
def foto(nome, f, loc, dist, d):
    sc.frame_set(f); rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\carros", nome))
foto("q_geral_180.png", 180, (6, 18, 1), 40, (0.5, -0.75, 0.45))
foto("q_onibus_curva.png", 200, (18, 26, 1.5), 16, (0.2, -0.9, 0.5))
foto("q_kia_curva.png", 175, (11, 22, 0.6), 8, (0.3, -0.9, 0.3))
sc.frame_set(1)
