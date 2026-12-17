# 18/10/2026 — Corpo inteiro + shape (frente, trás, lado, cima) em QUADROS = [(ação, quadro, sufixo), ...]
import bpy, os
from mathutils import Vector
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 420, 520
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos\corpo"; os.makedirs(PASTA, exist_ok=True)
for nome, f, suf in QUADROS:
    G.animation_data.action = bpy.data.actions[nome]; SK.animation_data.action = bpy.data.actions.get(nome.split('.')[0].replace('_BK', '') + "_skate"); sc.frame_set(f); bpy.context.view_layer.update()
    c = G.matrix_world @ G.pose.bones['Hips'].head - Vector((0, 0, 0.2))
    rt = (G.matrix_world @ G.pose.bones['RightUpLeg'].head) - (G.matrix_world @ G.pose.bones['LeftUpLeg'].head); rt.z = 0; rt.normalize()
    fr = rt.cross(Vector((0, 0, 1))); toe = (G.matrix_world @ G.pose.bones['RightToeBase'].head) - (G.matrix_world @ G.pose.bones['RightFoot'].head)
    if fr.dot(Vector((toe.x, toe.y, 0))) < 0: fr = -fr
    for v, dv in (("frente", fr + Vector((0, 0, 0.2))), ("tras", -fr + Vector((0, 0, 0.2))), ("lado", rt + Vector((0, 0, 0.15))), ("cima", fr * 0.3 + Vector((0, 0, 1)))):
        rv.view_location = c; rv.view_distance = 2.2; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        sc.render.filepath = os.path.join(PASTA, f"{nome}_{f:02d}{suf}_{v}.png")
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True; print("fotos corpo ok")
