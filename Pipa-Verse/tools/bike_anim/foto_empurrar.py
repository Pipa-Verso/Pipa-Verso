import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions['empurrar_bmx']; sc.frame_set(0); bpy.context.view_layer.update()
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sc.render.resolution_x, sc.render.resolution_y = 520, 520
c = G.matrix_world @ G.pose.bones['Spine'].head; ch = G.matrix_world @ G.pose.bones['RightHand'].head
for nome, dv, d, cc in (('frente', Vector((0, -1, 0.25)), 2.2, c), ('lado', Vector((1, 0, 0.2)), 2.2, c), ('cima', Vector((0.1, 0.1, 1)), 2.0, c), ('maos', Vector((0.2, -1, 0.6)), 0.8, ch)):
    rv.view_location = cc; rv.view_distance = d; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
    bpy.data.images['Render Result'].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos", f"emp_{nome}.png"))
sp.overlay.show_overlays = True; print("ok")
