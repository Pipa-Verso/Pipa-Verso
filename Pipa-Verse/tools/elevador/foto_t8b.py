import sys, bpy, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
from mathutils import Vector
r = bpy.data.objects["Elevador_T8"]; M = r.matrix_world
foto_lib.foto("t8b_entrada", tuple(M @ Vector((0, 1.0, 3.5))), 20, 0, 8, lente=28)
foto_lib.foto("t8b_entrada_lado", tuple(M @ Vector((0, 1.0, 2.5))), 14, 35, 10, lente=28)
foto_lib.foto("t8b_recepcao", tuple(M @ Vector((0, -8.0, 1.6))), 7.5, 0, 4, lente=22)
t = bpy.data.objects["Elevador_T8_Topo"]; Mt = t.matrix_world
foto_lib.foto("t8b_topo", tuple(Mt @ Vector((0, 0.5, 1.4))), 7, 180, 15, lente=24)
foto_lib.foto("t8b_topo_geral", (449.26, 369.96, 75), 22, 230, 35, lente=28)
p = bpy.data.objects["T8_Parapeito_Remendo"].matrix_world.translation
foto_lib.foto("t8b_vao", (p.x, p.y, p.z + 0.3), 5, 0, 30, lente=28)
bpy.ops.wm.save_mainfile(); print("salvo")
