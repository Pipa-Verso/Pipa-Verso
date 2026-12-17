import bpy, os
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\pipa_anim\fotos"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; K = bpy.data.objects["pipa_planar"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
sp = area.spaces.active; rv = sp.region_3d
if bpy.context.screen.is_animation_playing:
    with bpy.context.temp_override(window=w, area=area): bpy.ops.screen.animation_cancel(restore_frame=False)
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sp.shading.color_type = 'MATERIAL'
sc.frame_set(15)
M = K.matrix_world; X = M.col[0].xyz.normalized(); Y = M.col[1].xyz.normalized(); Z = M.col[2].xyz.normalized()
mao = M @ Vector((-0.28, 0.104, 0))
sc.render.resolution_x, sc.render.resolution_y = 700, 450
for nome, d, dist in (("cima", Z * 1.0 + Y * 0.3 + X * 0.2, 0.55), ("frente", -Y * 1.0 + Z * 0.15, 0.45), ("baixo_frente", Y * 1.0 - Z * 0.25, 0.5)):
    rv.view_location = mao; rv.view_distance = dist; rv.view_perspective = 'PERSP'
    rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"seda_{nome}.png"))
sp.overlay.show_overlays = True
print("ok")
