import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; R = bpy.data.objects["BMX_Azul"]
G.animation_data.action = bpy.data.actions["montar_bmx"]; R.animation_data.action = bpy.data.actions["montar_bmx_bike"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
O = G.matrix_world.translation.copy(); O.z = 0
F = Vector((0, -1, 0)); L = Vector((1, 0, 0)); U = Vector((0, 0, 1))
sc.render.resolution_x, sc.render.resolution_y = 420, 500
VISTAS = {"frente": F + U * 0.15, "esq": L + F * 0.3 + U * 0.15, "dir": -L + F * 0.3 + U * 0.15}
for q in globals().get("QS", (0, 8, 14, 18, 20, 22, 26, 30, 34, 38)):
    sc.frame_set(q)
    for nome, d in VISTAS.items():
        rv.view_location = O + U * 0.6 + L * 0.2; rv.view_distance = 2.9; rv.view_perspective = 'PERSP'
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"montar_bmx_{q:02d}_{nome}.png"))
sp.overlay.show_overlays = True
print("ok")
