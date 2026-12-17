import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene; P = G.pose.bones
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
G.animation_data.action = bpy.data.actions['xl_remar_APROVADA']; SK.animation_data.action = bpy.data.actions['xl_remar_APROVADA_skate']
sp.overlay.show_overlays = False; sc.render.resolution_x, sc.render.resolution_y = 900, 700
for f in (12, 32):
    sc.frame_set(f); bpy.context.view_layer.update()
    c = sum(((G.matrix_world @ P[b].head) for b in ("LeftToeBase", "RightToeBase", "LeftFoot", "RightFoot")), Vector((0, 0, 0))) / 4
    for nome, dv in (("a", Vector((-1, -0.6, 0.35))), ("b", Vector((0.3, -1, 0.5)))):
        rv.view_location = c; rv.view_distance = 0.8; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        sc.render.filepath = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01c_remada", f"teste_tenis_q{f}_{nome}.png")
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True; print("ok")
