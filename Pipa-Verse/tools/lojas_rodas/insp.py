import bpy, os
R = r"D:\Pipa Verse\Pipa-Verse"
with bpy.data.libraries.load(R + r"\Elementos Cenario\Bikes\bmx-bikes\source\Bike.blend") as (a, b):
    print("colecoes:", a.collections); print("objs:", len(a.objects), a.objects[:80])
