import sys, bpy, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
from mathutils import Vector
bpy.context.scene.frame_set(1)
def vista_bot(nome, obj, dist, lente=30):
    b = bpy.data.objects[obj]; M = b.matrix_world; n = M.to_3x3() @ Vector((0, 1, 0)); n.z = 0; n.normalize()
    alvo = M @ Vector((0.45, 0, 0.1))
    foto_lib.foto(nome, tuple(alvo), dist, math.degrees(math.atan2(n.x, -n.y)) + 12, 4, lente=lente)
for T in ("T3", "T1", "T8"):
    vista_bot(f"bot_{T}_terreo", f"{T}_Botoeira_Terreo", 2.8)
    vista_bot(f"bot_{T}_topo", f"{T}_Botoeira_Topo", 2.8)
b = bpy.data.objects["T3_Botoeira_Terreo"]; M = b.matrix_world; n = M.to_3x3() @ Vector((0, 1, 0))
foto_lib.foto("bot_T3_perto", tuple(M @ Vector((0, 0.02, 0))), 0.45, math.degrees(math.atan2(n.x, -n.y)), 0, lente=35)
foto_lib.foto("bot_T8_parapeito", (449.26, 379.2, 74.3), 7, 180, 30, lente=28)
bpy.ops.wm.save_mainfile(); print("salvo")
