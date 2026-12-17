import bpy
from mathutils import Vector as V
arm = bpy.data.objects["Quati_rig"]; arm.animation_data.action = bpy.data.actions["qt_andar"]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Quati_jogo")
OVERLAYS = False; SHADING = 'MATERIAL'
for q in (0, 4, 8, 12, 16, 20):
    bpy.context.scene.frame_set(q); bpy.context.view_layer.update()
    for vv in ("lado", "baixo"):
        COL = "Quati_jogo"; VISTA = vv; NOME = f"qtand_{vv}_{q:02d}"; OBJS = ["Quati"]; FIXO = (V((-0.15, -0.34, 0.0)), V((0.15, 0.45, 0.45)))
        exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
