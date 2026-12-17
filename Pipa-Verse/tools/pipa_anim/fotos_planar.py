import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\pipa_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["planar"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
O = G.matrix_world.translation.copy(); O.z = 0
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
VISTAS = {"frente": (O + U * 1.2, 4.0, F * 1.0 + U * 0.15), "lado": (O + U * 1.2, 4.0, -L * 1.0 + U * 0.1),
          "tras34": (O + U * 1.3, 4.0, -F * 0.8 + L * 0.6 + U * 0.35), "maos": (O + U * 1.95 + F * 0.1, 1.2, F * 1.0 - L * 0.3 + U * 0.5)}
sc.render.resolution_x, sc.render.resolution_y = 520, 520
for nome, (alvo, dist, d) in VISTAS.items():
    for fr in (0, 15, 30):
        sc.frame_set(fr)
        rv.view_location = alvo; rv.view_distance = dist; rv.view_perspective = 'PERSP'
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"planar_{nome}_{fr:02d}.png"))
sp.overlay.show_overlays = True
print("ok")
