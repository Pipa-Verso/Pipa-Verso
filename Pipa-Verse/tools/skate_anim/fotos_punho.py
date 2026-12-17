import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sc.render.resolution_x, sc.render.resolution_y = 360, 360
for acao, q in (('sk_pegar', 22), ('sk_pegar', 28), ('sk_carregar', 0), ('sk_largar', 10)):
    G.animation_data.action = bpy.data.actions[acao]; SK.animation_data.action = bpy.data.actions[acao + '_skate']; sc.frame_set(q); bpy.context.view_layer.update()
    c = G.matrix_world @ G.pose.bones['RightHand'].head
    for nome, dv in (('a', Vector((-1, 0.3, 0.3))), ('b', Vector((0.3, -1, 0.2))), ('c', Vector((1, 0.5, 0.6)))):
        rv.view_location = c; rv.view_distance = 0.28; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images['Render Result'].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos", f"pu_{acao}_{q}_{nome}.png"))
sp.overlay.show_overlays = True; print("ok")
