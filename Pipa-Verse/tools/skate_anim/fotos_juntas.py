# 18/10/2026 — Zoom nas juntas das pernas (lei: olhar cada junta antes de mostrar): virilha/quadril, joelhos e tornozelos,
# em QUADROS = [(ação, quadro), ...], de frente, de trás e de lado.
import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 480, 420
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos\juntas"; os.makedirs(PASTA, exist_ok=True)
H = lambda b: G.matrix_world @ G.pose.bones[b].head
for nome, f in QUADROS:
    G.animation_data.action = bpy.data.actions[nome]; SK.animation_data.action = bpy.data.actions.get(nome + "_skate"); sc.frame_set(f); bpy.context.view_layer.update()
    alvos = {"virilha": (H('Hips'), 0.75), "joelhos": ((H('LeftLeg') + H('RightLeg')) / 2, 0.95), "tornoz": ((H('LeftFoot') + H('RightFoot')) / 2, 0.95)}
    for j, (c, dist) in alvos.items():
        for v, dv in (("frente", Vector((0, -1, 0.15))), ("tras", Vector((0, 1, 0.15))), ("lado", Vector((1, 0, 0.1)))):
            rv.view_location = c; rv.view_distance = dist; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
            sc.render.filepath = os.path.join(PASTA, f"{nome}_{f:02d}_{j}_{v}.png")
            with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True; print("fotos juntas ok")
