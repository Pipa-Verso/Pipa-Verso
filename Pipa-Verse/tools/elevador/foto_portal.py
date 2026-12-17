import sys, bpy, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
from mathutils import Vector
cena = bpy.context.scene
def vista(nome, raiz, local, dist, pitch, lente=24):
    r = bpy.data.objects[raiz]; M = r.matrix_world; n = M.to_3x3() @ Vector((0, 1, 0))
    foto_lib.foto(nome, tuple(M @ Vector(local)), dist, math.degrees(math.atan2(n.x, -n.y)), pitch, lente=lente)
for f, tag in ((1, "fechada"), (61, "aberta")):
    cena.frame_set(f)
    g = bpy.data.objects["T3_Elevador_Terreo"]; c = g.matrix_world.translation
    foto_lib.foto(f"pt_T3_{tag}", (c.x, c.y + 2.0, 1.5), 4.5, 180, 3, lente=24)
    vista(f"pt_T1_{tag}", "T1_Elevador_Terreo", (0, 2.0, 1.35), 4.5, 3)
    vista(f"pt_T8topo_{tag}", "Elevador_T8_Topo", (0, 0.3, 1.5), 6.0, 8)
    vista(f"pt_T5topo_{tag}", "Elevador_T5_Topo", (0, 0.3, 1.5), 6.0, 8)
cena.frame_set(1)
foto_lib.foto("pt_T8_planta", (446.0, 369.96, 74), 16, 0, 89, lente=35)
foto_lib.foto("pt_T8_geral", (449.26, 369.96, 76), 24, 250, 30, lente=28)
