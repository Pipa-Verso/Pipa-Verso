import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
O = G.matrix_world.translation.copy(); O.z = 0
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
sc.render.resolution_x, sc.render.resolution_y = 520, 520
fotos = []
for acao in ("pedalar_sentado_bmx", "pedalar_bmx_APROVADA"):
    G.animation_data.action = bpy.data.actions[acao]
    for fr in (0, 9):
        sc.frame_set(fr)
        for nome, alvo, d, dist in (("lado", O + U * 0.6 + F * 0.15, L + U * 0.1, 2.6), ("selim", O + Vector((0, 0.1, 0.65)), L + U * 0.25 - F * 0.2, 0.8)):
            rv.view_location = alvo; rv.view_distance = dist; rv.view_perspective = 'PERSP'
            rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
            f = os.path.join(PASTA, f"{acao}_{nome}_{fr:02d}.png"); bpy.data.images["Render Result"].save_render(f); fotos.append(f)
sp.overlay.show_overlays = True
print("ok")
