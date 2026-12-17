import sys, bpy; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
# mesma vista relativa nas duas cópias: original intacto (centro 440, 520) e o da T3 (centro XC, YCAB)
g = bpy.data.objects["T3_Elevador_Terreo"]; c = g.matrix_world.translation
for nome, (x, y, z) in (("orig", (440.0, 520.0, 0.15)), ("t3", (c.x, c.y, c.z))):
    foto_lib.foto(f"k_{nome}_fundo", (x, y - 0.3, z + 1.45), 1.0, 180, 0, lente=16)
    foto_lib.foto(f"k_{nome}_frente", (x, y + 0.3, z + 1.45), 1.0, 0, 0, lente=16)
