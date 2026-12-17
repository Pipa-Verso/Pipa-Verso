import bpy
from mathutils import Vector as V
arm = bpy.data.objects["Capivara_rig"]; arm.animation_data.action = bpy.data.actions["cap_comer"]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Capivara_jogo")
OVERLAYS = False; SHADING = 'MATERIAL'
for q in (0, 12, 24, 48):
    bpy.context.scene.frame_set(q); bpy.context.view_layer.update()
    for vv in ("lado", "tres4", "rosto34"):
        COL = "Capivara_jogo"; VISTA = vv; NOME = f"capcom_{vv}_{q:02d}"; OBJS = ["Capivara"]; FIXO = (V((-0.25, -0.62, 0.0)), V((0.25, 0.47, 0.63)))
        exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
