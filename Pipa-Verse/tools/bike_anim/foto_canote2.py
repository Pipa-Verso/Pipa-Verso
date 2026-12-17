import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
esc = [bpy.data.objects[n] for n in ("Genies", "Default", "unified-face") if bpy.data.objects.get(n)]
for o in esc: o.hide_set(True)
sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'
O = bpy.data.objects["BMX_Azul"].matrix_world.translation.copy()
sc.render.resolution_x, sc.render.resolution_y = 500, 500
for nome, d in (("lado_esq", Vector((1, 0.1, 0.1))), ("lado_dir", Vector((-1, 0.2, 0.05))), ("tras_baixo", Vector((-0.5, 1, -0.1))), ("frente_cima", Vector((0.3, -1, 0.5)))):
    rv.view_location = O + Vector((0, 0.11, 0.64)); rv.view_distance = 0.45; rv.view_perspective = 'PERSP'
    rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"canote2_{nome}.png"))
for o in esc: o.hide_set(False)
sp.overlay.show_overlays = True
print("ok")
