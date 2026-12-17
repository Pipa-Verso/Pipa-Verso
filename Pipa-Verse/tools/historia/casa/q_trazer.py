# 16/10/2026 — Cap. 2: oficina improvisada no quintal do Digo (G125). Traz do Vila do Relo.blend só o que fica a até 28 m da
# casa do Digo (casas vizinhas, chão, muros, árvores), para modelar a oficina no lugar certo e com as medidas reais.
import bpy
from mathutils import Vector
ORIG = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Vila do Relo\Vila do Relo.blend"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\quintal_digo\Quintal_Digo.blend"
bpy.ops.wm.read_homefile(use_empty=True)
with bpy.data.libraries.load(ORIG, link=False) as (src, dst):
    dst.objects = list(src.objects)
cena = bpy.context.scene.collection
for o in dst.objects:
    if o: cena.objects.link(o)
bpy.context.view_layer.update()
g = [o for o in bpy.data.objects if o.name.startswith("Casa_G125") and o.type == "MESH"]
pts = [o.matrix_world @ Vector(c) for o in g for c in o.bound_box]
mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)])
C = (mn + mx) / 2; R = 28.0
print("G125:", [round(v, 2) for v in mn], [round(v, 2) for v in mx])
fora = []
for o in bpy.data.objects:
    if o.type not in ("MESH", "EMPTY", "CURVE"): fora.append(o); continue
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    a = Vector([min(p[i] for p in bb) for i in range(3)]); b = Vector([max(p[i] for p in bb) for i in range(3)])
    if b.x < C.x - R or a.x > C.x + R or b.y < C.y - R or a.y > C.y + R: fora.append(o)
for o in fora: bpy.data.objects.remove(o, do_unlink=True)
for blk in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
    for d in list(blk):
        if d.users == 0: blk.remove(d)
print(len(bpy.data.objects), "objetos ficaram")
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
