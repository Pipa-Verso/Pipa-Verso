import bpy
from mathutils import Vector as V
arm = bpy.data.objects["Gato_rig"]; ad = arm.animation_data
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = bpy.data.actions["deitar"]; arm.hide_set(True); OVERLAYS = False; SHADING = 'MATERIAL'
for q in (0, 12, 20, 26, 32, 40):
    bpy.context.scene.frame_set(q); bpy.context.view_layer.update()
    for vv in ("rosto34", "baixo"):
        COL="Gato"; VISTA=vv; NOME=f"d2_{vv}_{q:02d}"; OBJS=["Gato"]; FIXO=(V((-0.1, -0.3, 0.0)), V((0.1, 0.25, 0.38)))
        exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
