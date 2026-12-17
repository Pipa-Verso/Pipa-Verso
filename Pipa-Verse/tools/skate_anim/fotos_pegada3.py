import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions['sk_pegar']; SK.animation_data.action = bpy.data.actions['sk_pegar_skate']
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sc.render.resolution_x, sc.render.resolution_y = 420, 420
for q in (19, 21, 24, 28):
    sc.frame_set(q); bpy.context.view_layer.update(); c = G.matrix_world @ G.pose.bones['RightHand'].head
    for nome, dv in (('cima', Vector((0.05, 0.05, 1))), ('lado', Vector((-1, 0.0, 0.15))), ('frente', Vector((0, -1, 0.2)))):
        rv.view_location = c; rv.view_distance = 0.9; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images['Render Result'].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos", f"p3_{nome}_{q}.png"))
sp.overlay.show_overlays = True; print("ok")
