import bpy, os
from mathutils import Vector
sc = bpy.context.scene
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; rv = sp.region_3d
R = bpy.data.objects["Veiculo_Onibus"]
def foto(nome, f, desl, dist, d):
    sc.frame_set(f); rv.view_location = R.matrix_world @ Vector(desl); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\carros", nome))


foto("on_novo_roda.png", 60, (-1.1, 0.5, 0.6), 7.5, (-1, 0.15, 0.2))
sc.frame_set(1)
