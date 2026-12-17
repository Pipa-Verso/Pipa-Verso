import bpy, json, collections
d = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/roupas/unity/dados/Camiseta_J1_F.json"))
for n in ('Corpo_F_7_roupa', 'Corpo_F_8_roupa'):
    z = [v.co.z for v in bpy.data.objects[n].data.vertices]
    print(n, 'z', round(min(z), 3), round(max(z), 3))
import exportar_unity as EU, importlib; importlib.reload(EU)
