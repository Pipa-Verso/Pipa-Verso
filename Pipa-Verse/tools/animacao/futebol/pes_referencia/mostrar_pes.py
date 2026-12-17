# Enquadra a grade PES no viewport (e numa câmera), deixa só a grade visível e toca em laço.  FOCO = None (tudo) ou "10" (uma linha)
import bpy, math
from mathutils import Vector
sc = bpy.context.scene; FOCO = globals().get("FOCO")
for nome in ("Bola", "model", "Genies", "Default", "unified-face"):
    ob = bpy.data.objects.get(nome)
    if ob: ob.hide_set(True)
arms = [o for o in bpy.data.collections["PES_Referencia"].objects if o.type == 'ARMATURE' and (FOCO is None or o.name.split("_")[1] == FOCO)]
xs = [o.location.x for o in arms] + ([o.location.x - 9 for o in arms] if FOCO is None else []); ys = [o.location.y for o in arms]
c = Vector(((min(xs) + max(xs)) / 2 - (6 if FOCO is None else 0), (min(ys) + max(ys)) / 2 - (4 if FOCO is None else 0), 0.8)); larg = max(max(xs) - min(xs), max(ys) - min(ys), 4)
from mathutils import Euler
rot = Euler((math.radians(38), 0, 0)).to_quaternion()     # olhando para +Y, de cima, sem rolar
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active; sp.overlay.show_overlays = True; sp.shading.type = 'SOLID'; sp.clip_end = 2000
            rv = sp.region_3d; rv.view_perspective = 'PERSP'; rv.view_location = c; rv.view_rotation = rot
            rv.view_distance = larg * (1.6 if FOCO else 0.92)
            with bpy.context.temp_override(window=w, area=a):
                if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
cam = bpy.data.objects.get("Camera_PES")
if cam is None:
    cam = bpy.data.objects.new("Camera_PES", bpy.data.cameras.new("Camera_PES")); bpy.data.collections["PES_Referencia"].objects.link(cam)
cam.data.clip_end = 2000; cam.rotation_mode = 'QUATERNION'; cam.rotation_quaternion = rot
cam.location = c + rot @ Vector((0, 0, larg * 0.92)); sc.camera = cam
print("na tela:", len(arms), "avatares; centro", tuple(round(x, 1) for x in c))
