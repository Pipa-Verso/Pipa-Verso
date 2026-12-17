import sys, bpy; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
g = bpy.data.objects["T3_Elevador_Terreo"]; c = g.matrix_world.translation
foto_lib.foto("p1_elevador_frente", (c.x, c.y + 1.0, 1.4), 3.4, 180, 4, lente=22)
foto_lib.foto("p2_dentro_fundo", (c.x, c.y - 0.3, 1.6), 1.0, 180, 0, lente=16)
foto_lib.foto("p3_dentro_botoes", (c.x, c.y - 0.2, 1.5), 0.9, 25, -5, lente=16)
foto_lib.foto("p4_recepcao", (413.9, 468.5, 1.5), 6.5, 180, 5, lente=22)
bpy.ops.wm.save_mainfile(); print("salvo")
