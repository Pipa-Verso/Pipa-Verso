# Foto ortográfica de frente da fila de modelos com os bonecos de 1,75 m.
import bpy, math
from mathutils import Vector
cena = bpy.context.scene
for c in bpy.data.collections:
    if c.name.startswith("MOD_"): c.hide_viewport = False; c.hide_render = False
ps = [o.matrix_world @ Vector(c) for o in bpy.data.objects if o.type == 'MESH' and (o.name.startswith("REF_") or any(p.name.startswith("CASA_") for p in [o.parent] if p) or (o.parent and o.parent.parent)) for c in o.bound_box]
cams = [o for o in bpy.data.objects if o.name.startswith("CASA_")]
lo = Vector((min(p.x for p in ps), 0, 0)); hi = Vector((max(p.x for p in ps), 0, max(p.z for p in ps)))
cam = bpy.data.objects["CAM_foto"]; cena.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = (hi.x - lo.x) * 1.04
cena.render.resolution_x, cena.render.resolution_y = 2400, 700
cam.location = ((lo.x + hi.x) / 2, -300, cam.data.ortho_scale * 700 / 2400 / 2 - 1)
cam.rotation_euler = (math.radians(90), 0, 0)
cena.render.filepath = r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\fotos\fila_frente.png"
bpy.ops.render.opengl(write_still=True, view_context=False)
cam.data.type = 'PERSP'
print("largura", hi.x - lo.x, "altura", hi.z)
