import sys, importlib, bpy, random
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G
importlib.reload(G)
G.lib_palmeiras()
velho = bpy.data.objects["LIB_Palmeira"].data
r = random.Random(3); n = 0
for o in bpy.data.objects:
    if o.type == 'MESH' and o.data == velho and o.name != "LIB_Palmeira":
        h = o.scale.x * 9.44
        o.data = bpy.data.objects[f"LIB_Palmeira3D_{r.randint(1,3)}"].data
        s = h / 9.6; o.scale = (s, s, s); n += 1
bpy.data.objects.remove(bpy.data.objects["LIB_Palmeira"], do_unlink=True)
bpy.ops.outliner.orphans_purge(do_recursive=True)
print("trocadas", n)
print(G.foto("perto_palmeira", (-60, -40, 25), (-75, -10, 3), lente=35))
