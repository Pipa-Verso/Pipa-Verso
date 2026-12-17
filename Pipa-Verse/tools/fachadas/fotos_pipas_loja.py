# 17/10/2026: fotos da Reelo Pipas com as pipas realistas (viewport, material preview), para o Eduardo aprovar
import bpy, os
from mathutils import Vector
OUT = "D:/Pipa Verse/Pipa-Verse/tools/fachadas/fotos_pipa_realista"
sc = bpy.context.scene
cam = bpy.data.objects.get("cam_pr") or bpy.data.objects.new("cam_pr", bpy.data.cameras.new("cam_pr"))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
sc.camera = cam; cam.data.clip_start = 0.02
sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
exp0 = sc.view_settings.exposure
def foto(nome, pos, alvo, lente=28, exp=0.0):
    sc.view_settings.exposure = exp0 + exp
    cam.location = Vector(pos); cam.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lente
    bpy.context.view_layer.update()
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                sp = a.spaces[0]; sp.region_3d.view_perspective = 'CAMERA'; sp.shading.type = 'MATERIAL'
                sp.shading.use_scene_lights = True; sp.shading.use_scene_world = False; sp.overlay.show_overlays = False
                with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                    sc.render.filepath = f"{OUT}/{nome}.png"; bpy.ops.render.opengl(write_still=True, view_context=True)
                print("foto", nome); return
foto("1_fachada", (25.0, 63.0, 2.4), (25.5, 55.0, 2.8), 26)
foto("2_expositor_perto", (29.55, 57.6, 1.6), (29.55, 56.16, 1.5), 35)
foto("3_placa_perto", (27.6, 58.6, 4.6), (27.3, 55.7, 4.6), 30)
foto("4_painel", (22.3, 54.6, 1.75), (29.7, 53.1, 1.8), 24, -0.9)
foto("5_painel_perto", (28.3, 53.1, 1.8), (29.7, 53.1, 1.8), 30, -0.9)
foto("6_fundo_logo_teto", (25.0, 54.7, 1.6), (26.0, 51.3, 2.0), 22, -0.9)
sc.view_settings.exposure = exp0
