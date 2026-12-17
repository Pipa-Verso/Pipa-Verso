import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions['empurrar_bmx']; sc.frame_set(0); bpy.context.view_layer.update()
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sc.render.resolution_x, sc.render.resolution_y = 400, 400; i = 0
for l in ('Left', 'Right'):
    c = G.matrix_world @ G.pose.bones[l + 'HandMiddle1'].head
    for dv in (Vector((0, -1, 0.3)), Vector((1 if l == 'Right' else -1, 0, 0.2)), Vector((0, 0.3, -1))):
        rv.view_location = c; rv.view_distance = 0.22; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images['Render Result'].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos", f"dedo_{i}.png")); i += 1
sp.overlay.show_overlays = True; print("ok")
