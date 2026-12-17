# Apaga as BMX (peças desalinhadas por rodadas anteriores) e traz de novo do Bike.blend original; depois montar_bmx.py
# monta e grava o repouso de cada peça na propriedade "repouso" (o gerador usa só esse repouso, nunca o estado da cena).
import bpy
col = bpy.data.collections["BMX"]
objs = list(col.objects)
acts = {o.animation_data.action for o in objs if o.animation_data and o.animation_data.action}
bpy.data.batch_remove(objs)
for a in acts:
    if a and a.users <= 1: bpy.data.actions.remove(a)
for m in [m for m in bpy.data.meshes if m.users == 0]: bpy.data.meshes.remove(m)
SRC = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Bikes\bmx-bikes\source\Bike.blend"
with bpy.data.libraries.load(SRC, link=False) as (src, dst):
    dst.objects = list(src.objects)
for o in dst.objects:
    if o: col.objects.link(o)
print("BMX recarregadas:", len(dst.objects))
