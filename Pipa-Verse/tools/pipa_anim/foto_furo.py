import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\pipa_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; K = bpy.data.objects["pipa_planar"]; pk = bpy.data.objects["pipa_pegar"]
G.animation_data.action = bpy.data.actions["planar_APROVADA"]; K.hide_set(False); pk.hide_set(True)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
sc.frame_set(15)
M = K.matrix_world; X = M.col[0].xyz.normalized(); Y = M.col[1].xyz.normalized(); Z = M.col[2].xyz.normalized()
alvo = M @ Vector((0.30, 0.05, 0.03))
sc.render.resolution_x, sc.render.resolution_y = 700, 450
for nome, d, dist in (("furo_cima", Z * 1.0 - Y * 0.4 + X * 0.3, 0.6), ("furo_tras", -Y * 1.0 + Z * 0.3, 0.6)):
    rv.view_location = alvo; rv.view_distance = dist; rv.view_perspective = 'PERSP'
    rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, nome + ".png"))
sp.overlay.show_overlays = True
G.animation_data.action = bpy.data.actions["pegar_pipa"]; K.hide_set(True); pk.hide_set(False)
print("ok")
