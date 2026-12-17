import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
G.hide_set(True); bpy.data.objects["Default"].hide_set(True); f = bpy.data.objects.get("unified-face")
if f: f.hide_set(True)
sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'
O = bpy.data.objects["BMX_Azul"].matrix_world.translation.copy()
sc.render.resolution_x, sc.render.resolution_y = 600, 600
for nome, d in (("lado", Vector((1, 0.2, 0.15))), ("tras", Vector((0.4, 1, 0.3)))):
    rv.view_location = O + Vector((0, 0.08, 0.66)); rv.view_distance = 0.6; rv.view_perspective = 'PERSP'
    rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"canote_{nome}.png"))
G.hide_set(False); bpy.data.objects["Default"].hide_set(False)
if f: f.hide_set(False)
sp.overlay.show_overlays = True
print("ok")
