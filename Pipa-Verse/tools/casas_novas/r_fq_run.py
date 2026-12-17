VISTAS = [("prc_drone_sul2","alto",(740,-140),(740,-100,40))]
# Fotos da prévia das quadras: de cima (ortográfica) e na altura dos olhos (1,7 m) em ruas escolhidas.
# VISTAS = [(nome, tipo, (x, y), alvo_ou_lado, extra)]; render OpenGL pela câmera CAM_foto, Workbench com textura.
import bpy, math, os, json
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\fotos"
cena = bpy.context.scene; cam = bpy.data.objects["CAM_foto"]; cena.camera = cam
sh = cena.display.shading; sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = True
cena.display.shading.show_cavity = False
cam.data.clip_start = 0.1; cam.data.clip_end = 3000
VISTAS = globals().get("VISTAS") or []
for nome, tipo, (x, y), arg in VISTAS:
    if tipo == "cima":
        cam.data.type = 'ORTHO'; cam.data.ortho_scale = arg
        cam.location = (x, y, 400); cam.rotation_euler = (0, 0, 0)
        cena.render.resolution_x, cena.render.resolution_y = 1600, 1200
    elif tipo == "olho":
        cam.data.type = 'PERSP'; cam.data.lens = 24
        alvo = Vector((arg[0], arg[1], 4.0)); cam.location = (x, y, 1.7)
        cam.rotation_euler = (alvo - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cena.render.resolution_x, cena.render.resolution_y = 1600, 900
    else:  # "alto": perspectiva de drone
        cam.data.type = 'PERSP'; cam.data.lens = 28
        alvo = Vector((arg[0], arg[1], 0)); cam.location = (x, y, arg[2])
        cam.rotation_euler = (alvo - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cena.render.resolution_x, cena.render.resolution_y = 1600, 900
    cena.render.filepath = os.path.join(P, f"q_{nome}.png")
    bpy.ops.render.opengl(write_still=True, view_context=False)
    print("foto", nome)
cam.data.type = 'PERSP'
