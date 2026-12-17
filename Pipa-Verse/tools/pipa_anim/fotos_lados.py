import bpy, os
bpy.data.objects["Genies"].animation_data.action = bpy.data.actions["empinar_lados"]
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\pipa_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
O = G.matrix_world.translation.copy(); O.z = 0
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
VISTAS = {
 "corpo_34": (O + U * 0.85, 2.8, F * 1.0 - L * 0.7 + U * 0.2),
 "lado_dir": (O + U * 0.95 + F * 0.2, 2.2, -L * 1.0 + U * 0.1),
 "maos": (O + U * 0.95 + F * 0.25, 1.1, F * 1.0 + L * 0.45 + U * 0.3),
 "mao_linha": (O + U * 1.25 + F * 0.3 - L * 0.12, 0.6, -L * 0.8 + F * 0.6 + U * 0.2),
}
sc.render.resolution_x, sc.render.resolution_y = 560, 560
for nome, (alvo, dist, d) in VISTAS.items():
    for fr in (0, 15, 30):
        sc.frame_set(fr)
        rv.view_location = alvo; rv.view_distance = dist; rv.view_perspective = 'PERSP'
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area):
            bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"lados_{nome}_{fr:02d}.png"))
sp.overlay.show_overlays = True
