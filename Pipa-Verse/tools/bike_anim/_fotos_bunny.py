import bpy, os, math
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos"; os.makedirs(PASTA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["bmx_bunnyhop"]
BR = bpy.data.objects["BMX_Azul"]; BR.animation_data.action = bpy.data.actions["bmx_bunnyhop_bike"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'
sc.render.resolution_x, sc.render.resolution_y = 640, 760
for vista, d in (("frente", Vector((0, -1, 0.15))), ("lado", Vector((1, 0, 0.12))), ("tres4", Vector((0.7, -0.7, 0.3)))):
    for fr in (0, 11, 15, 19, 24, 29, 33, 41):
        sc.frame_set(fr); bpy.context.view_layer.update()
        rv.view_location = (G.matrix_world @ G.pose.bones['Hips'].head) + Vector((0, -0.2, -0.15)); rv.view_distance = 2.7; rv.view_perspective = 'PERSP'
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"bunny_{vista}_{fr:02d}.png"))
sp.overlay.show_overlays = True
print('fotos ok')
# zoom nas juntas (lei: olhar cada articulação de perto) — mão direita, pé direito, quadril/virilha
sp.overlay.show_overlays = False
for fr in (15, 24, 33):
    sc.frame_set(fr); bpy.context.view_layer.update()
    for nome, osso, d, dist in (("mao", "RightHand", Vector((0.9, -0.5, 0.4)), 0.55), ("pe", "RightFoot", Vector((1, -0.3, 0.1)), 0.6), ("virilha", "Hips", Vector((0.8, -0.8, -0.2)), 0.9)):
        rv.view_location = G.matrix_world @ G.pose.bones[osso].head; rv.view_distance = dist; rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"bunny_zoom_{nome}_{fr:02d}.png"))
sp.overlay.show_overlays = True; sc.frame_set(0)
print("zoom ok")
