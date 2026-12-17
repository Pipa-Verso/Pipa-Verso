import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["pedalar_bmx"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
sc.frame_set(0); sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
O = G.matrix_world.translation.copy(); O.z = 0
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
sc.render.resolution_x, sc.render.resolution_y = 640, 480
for nome, alvo, d in (("mao_E_frente", O + Vector((0.206, -0.571, 0.92)), F * 1.0 + L * 0.4 + U * 0.3), ("mao_D_frente", O + Vector((-0.201, -0.571, 0.92)), F * 1.0 - L * 0.4 + U * 0.3),
                      ("mao_E_baixo", O + Vector((0.206, -0.571, 0.92)), F * 0.6 + L * 0.5 - U * 0.6), ("maos_cima", O + Vector((0, -0.571, 0.92)), U + F * 0.4)):
    rv.view_location = alvo; rv.view_distance = 0.35 if nome != "maos_cima" else 0.8; rv.view_perspective = 'PERSP'
    rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"bmx_{nome}.png"))
sp.overlay.show_overlays = True
print("ok")
