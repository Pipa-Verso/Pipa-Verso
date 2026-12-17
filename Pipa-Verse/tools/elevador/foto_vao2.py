import sys, bpy, json; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
for T, yaw in (("T3", 0), ("T1", 90), ("T9", 90)):
    o = bpy.data.objects[f"{T}_Parapeito_Remendo"]; c = o.matrix_world.translation
    foto_lib.foto(f"vao2_{T}", (c.x, c.y, c.z + 0.2), 6, yaw, 30, lente=28)
bpy.ops.wm.save_mainfile(); print("salvo")
