import bpy
from mathutils import Vector as V
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fucar_quati.py", encoding="utf-8").read()
exec(src.split("lo, hi = 0.0, 1.0")[0])
arm.animation_data.action = None; PRM.update(dict(zip("ltnh", globals().get("CAND", g["fucar_prm"])))); pose(1.0, 1.0)
arm.hide_set(True); OVERLAYS = False; SHADING = 'MATERIAL'
for c in bpy.data.collections: c.hide_viewport = (c.name != "Quati_jogo")
for v in ("lado", "outro", "baixo", "rosto34"):
    COL = "Quati_jogo"; VISTA = v; NOME = f"cand_{v}"; OBJS = ["Quati"]; FIXO = (V((-0.09, -0.30, 0.0)), V((0.09, -0.02, 0.20)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
