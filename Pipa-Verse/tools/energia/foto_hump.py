import bpy, os
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\tools\energia\fotos"
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; rv = sp.region_3d
def foto(nome, loc, dist, d):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(P, nome))
foto("hump_a.png", (104, 72, 12.5), 14, (-0.6, -0.5, 0.6))
foto("hump_b.png", (104, 72, 12.5), 25, (0, 0, 1))
