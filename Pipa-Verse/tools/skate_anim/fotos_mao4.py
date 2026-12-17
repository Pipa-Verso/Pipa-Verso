import bpy, os
from mathutils import Vector, Matrix
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sc.render.resolution_x, sc.render.resolution_y = 380, 380
for acao, q in (('sk_pegar', 21), ('sk_pegar', 30), ('sk_carregar', 0), ('sk_largar', 14)):
    G.animation_data.action = bpy.data.actions[acao]; SK.animation_data.action = bpy.data.actions[acao + '_skate']; sc.frame_set(q); bpy.context.view_layer.update()
    c = G.matrix_world @ G.pose.bones['RightHand'].head
    for nome, dv, dist in (('lado', Vector((-1, 0, 0.2)), 0.35), ('frente', Vector((0, -1, 0.3)), 0.35), ('tras', Vector((0.3, 1, 0.4)), 0.35), ('corpo', Vector((-0.6, -1, 0.3)), 1.5)):
        rv.view_location = c if nome != 'corpo' else c - Vector((0, 0, 0.15)); rv.view_distance = dist; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images['Render Result'].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos", f"m4_{acao}_{q}_{nome}.png"))
sp.overlay.show_overlays = True; print("ok")
