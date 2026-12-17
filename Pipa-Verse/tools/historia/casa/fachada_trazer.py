# 16/10/2026: fachada da casa do jogador (G131) num arquivo próprio — traz do Vila do Relo.blend só as peças da G131
import bpy, os
from mathutils import Vector
ORIG = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Vila do Relo\Vila do Relo.blend"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\casa_jogador\Fachada_G131.blend"
bpy.ops.wm.read_homefile(use_empty=True)
with bpy.data.libraries.load(ORIG, link=False) as (src, dst):
    dst.objects = [n for n in src.objects if "G131" in n]
col = bpy.data.collections.new("G131"); bpy.context.scene.collection.children.link(col)
for o in dst.objects:
    if o: col.objects.link(o)
pts = []
for o in col.objects:
    if o.type == "MESH": pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
mn = [round(min(p[i] for p in pts), 2) for i in range(3)]; mx = [round(max(p[i] for p in pts), 2) for i in range(3)]
print(len(col.objects), "objetos; caixa", mn, mx)
for o in sorted(col.objects, key=lambda o: o.name): print(" ", o.name, o.type, [round(v, 2) for v in o.location], [round(v, 2) for v in o.dimensions])
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
