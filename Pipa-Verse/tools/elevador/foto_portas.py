import sys, bpy; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
g = bpy.data.objects["T3_Elevador_Terreo"]; c = g.matrix_world.translation
cena = bpy.context.scene
for f in (1, 13, 25, 37, 61, 109, 133, 157, 169):
    cena.frame_set(f)
    foto_lib.foto(f"q_porta_{f:03d}", (c.x, c.y + 1.0, 1.3), 3.6, 180, 3, lente=22)
d = [o for o in bpy.data.objects if o.name == "T3_Elevador_Terreo_Door_left"][0]
for f in range(1, 170, 6):
    cena.frame_set(f); print(f, round(d.location.x, 3))
cena.frame_set(1)
bpy.ops.wm.save_mainfile(); print("salvo")
