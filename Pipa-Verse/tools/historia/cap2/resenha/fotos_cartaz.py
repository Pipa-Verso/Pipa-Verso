# 18/10/2026: fotos do cartaz (frente, canto descolando de lado) — render pelo viewport.
import bpy, os
from mathutils import Vector
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\historia\cap2\resenha\fotos_resenha.py", encoding="utf-8").read().split("foto(\"01_geral\"")[0].split("O = bpy.data.objects")[0])
O = bpy.data.objects; sc = bpy.context.scene
cam = O.get("_CamFoto")
if cam is None:
    cam = bpy.data.objects.new("_CamFoto", bpy.data.cameras.new("_CamFoto")); sc.collection.objects.link(cam)
sc.camera = cam; sc.render.resolution_x, sc.render.resolution_y = 1000, 1250
def foto(nome, de, para, lente=50):
    cam.location = Vector(de); cam.data.lens = lente; cam.data.clip_start = 0.005
    cam.rotation_euler = (Vector(para) - Vector(de)).to_track_quat("-Z", "Y").to_euler()
    f = os.path.join(FOTOS, nome + ".png"); sc.render.filepath = f
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                sp = a.spaces[0]; sp.region_3d.view_perspective = 'CAMERA'; sp.shading.type = 'MATERIAL'
                sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True; sp.overlay.show_overlays = False
                with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                    bpy.ops.render.opengl(write_still=True, view_context=True)
                break
    print("foto", nome, os.path.exists(f))
foto("c1_cartaz_frente", (2.0, -1.25, 1.30), (2.0, 0, 1.30), 50)
foto("c2_cartaz_canto", (2.45, -0.30, 1.05), (2.17, 0, 1.06), 50)
foto("c3_cartaz_bolhas_rasante", (1.55, -0.22, 1.35), (2.05, 0, 1.30), 40)
