import sys, bpy, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
from mathutils import Vector
for T in ["T1", "T2", "T4", "T5", "T6", "T7", "T9", "T10", "T11", "T12"]:
    for nome, pref, alvo_local, dist, pitch, lente in (("fachada", f"Elevador_{T}", (0, 0.5, 4.0), 22, 8, 28), ("recepcao", f"Elevador_{T}", (0, -9.0, 1.6), 7.5, 4, 22), ("topo", f"Elevador_{T}_Topo", (0, 0.3, 1.4), 8, 10, 24)):
        r = bpy.data.objects[pref]; M = r.matrix_world
        n = (M.to_3x3() @ Vector((0, 1, 0))); alvo = M @ Vector(alvo_local)
        yaw = math.degrees(math.atan2(n.x, -n.y))
        foto_lib.foto(f"z_{T}_{nome}", tuple(alvo), dist, yaw, pitch, lente=lente)
