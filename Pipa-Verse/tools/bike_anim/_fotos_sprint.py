import bpy, os, math
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\fotos"; os.makedirs(PASTA, exist_ok=True)
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["pedalar_bmx_sprint"]
BR = bpy.data.objects["BMX_Azul"]; BR.animation_data.action = bpy.data.actions["bmx_balanco_sprint"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'
sc.render.resolution_x, sc.render.resolution_y = 420, 520
for vista, d in (("frente", Vector((0, -1, 0.15))), ("lado", Vector((1, 0, 0.12))), ("tres4", Vector((0.7, -0.7, 0.3)))):
    for fr in (0, 6, 9, 12, 18, 24, 27, 30):
        sc.frame_set(fr); bpy.context.view_layer.update()
        rv.view_location = (G.matrix_world @ G.pose.bones['Hips'].head) + Vector((0, -0.2, -0.15)); rv.view_distance = 2.9; rv.view_perspective = 'PERSP'
        rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images["Render Result"].save_render(os.path.join(PASTA, f"sprint_{vista}_{fr:02d}.png"))
sp.overlay.show_overlays = True
print('fotos ok')
