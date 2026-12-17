import bpy
from mathutils import Vector as V
arm = bpy.data.objects["Gato_rig"]; ad = arm.animation_data
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = bpy.data.actions["deitado"]; bpy.context.scene.frame_set(0); bpy.context.view_layer.update()
P = arm.pose.bones; print("deitado: joelho x", {l: round(P[f"perna.{l}"].head.x, 3) for l in "ED"}, "pata trás x", {l: round(P[f"dedost.{l}"].head.x, 3) for l in "ED"})
OVERLAYS = False; SHADING = 'MATERIAL'
for vv in ("cima", "tras", "rosto34", "lado"):
    COL="Gato"; VISTA=vv; NOME=f"deitado2_{vv}"; OBJS=["Gato"]; FIXO=(V((-0.12, -0.3, 0.0)), V((0.12, 0.3, 0.30)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
