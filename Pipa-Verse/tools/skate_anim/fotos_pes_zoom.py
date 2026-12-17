# 17/10/2026 — Zoom nos pés (lei: olhar cada junta antes de mostrar): um quadro de cada ação, vista de lado e de cima-frente.
import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 420, 360
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos\pes"; os.makedirs(PASTA, exist_ok=True)
for nome, f in QUADROS:
    G.animation_data.action = bpy.data.actions[nome]; SK.animation_data.action = bpy.data.actions[nome + "_skate"]; sc.frame_set(f); bpy.context.view_layer.update()
    c = ((G.matrix_world @ G.pose.bones['LeftFoot'].head) + (G.matrix_world @ G.pose.bones['RightFoot'].head)) / 2
    for v, dv in (("a", Vector((1, -0.3, 0.35))), ("b", Vector((-0.4, -1, 0.5)))):
        rv.view_location = c; rv.view_distance = 0.75; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        sc.render.filepath = os.path.join(PASTA, f"{nome}_{f:02d}_{v}.png")
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True; print("fotos pés ok")
