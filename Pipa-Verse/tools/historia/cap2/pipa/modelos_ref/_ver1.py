import bpy
from mathutils import Vector
FOTOS_PEDIDAS = ["Raia_estrela_laranja", "Leao", "Plastico_rosa_preto", "Losango_chevron"]
e = bpy.data.objects["Pipa_Leao"].location
FOTOS_PERTO = [("perto_leao_centro", e + Vector((0.15, -0.6, 0.35)), e + Vector((0, 0, 0.3)), 50),
               ("perto_raia_tras", bpy.data.objects["Pipa_Raia_estrela_laranja"].location + Vector((0.1, 0.5, 0.6)), bpy.data.objects["Pipa_Raia_estrela_laranja"].location + Vector((0, 0, 0.45)), 40)]
exec(open("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref/ver.py", encoding="utf-8").read())
