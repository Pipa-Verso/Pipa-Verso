import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\pipa_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["guardar_pipa"]
bpy.data.objects["pipa_planar"].hide_set(True); bpy.data.objects["pipa_pegar"].hide_set(True); bpy.data.objects["pipa_guardar"].hide_set(False)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
O = G.matrix_world.translation.copy(); O.z = 0
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
sc.render.resolution_x, sc.render.resolution_y = 400, 480
for nome, d in (("lado", -L * 1.0 + U * 0.1), ("tras34", -F * 0.8 + L * 0.6 + U * 0.3), ("frente34", F * 0.9 - L * 0.5 + U * 0.25)):
    for fr in (0, 4, 8, 12, 18, 22, 28, 34):
        sc.frame_set(fr)
        rv.view_location = O + U * 1.25; rv.view_distance = 3.6; rv.view_perspective = 'PERSP'
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"guardar_{nome}_{fr:02d}.png"))
sp.overlay.show_overlays = True
print("ok")
