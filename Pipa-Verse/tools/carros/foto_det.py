import bpy, sys
from mathutils import Vector
suf = bpy.app.driver_namespace.get("suf_foto", "antes")
sc = bpy.context.scene; sc.frame_set(1)
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; rv.view_perspective = 'PERSP'; sp.lens = 50
def foto(nome, alvo, dist, d):
    o = bpy.data.objects[alvo]; p = o.matrix_world.translation
    rv.view_location = p; rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(rf"D:\Pipa Verse\Pipa-Verse\tools\carros\{nome}_{suf}.png")
foto("det_kia_roda", "Kia_Roda_DE", 1.8, (-1, 0.2, 0.15))
foto("det_kia_corpo", "Veiculo_Kia", 6.5, (-0.8, 0.6, 0.35))
foto("det_onibus_roda", "Onibus_Roda_TE", 2.5, (-1, 0.1, 0.15))
