import bpy
from mathutils import Vector as V
OBJ = globals().get("OBJ", "Quati"); ARMN = globals().get("ARMN", "Quati_rig"); ACAO = globals().get("ACAO", "qt_andar"); QS = globals().get("QS", [2, 10])
g = bpy.data.objects[OBJ]; arm = bpy.data.objects[ARMN]; arm.animation_data.action = bpy.data.actions[ACAO]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != OBJ + "_jogo")
OVERLAYS = False; SHADING = 'MATERIAL'
for q in QS:
    bpy.context.scene.frame_set(q); bpy.context.view_layer.update()
    for v in globals().get("VISTAS_Z", ("lado", "outro", "tras", "baixo")):
        COL = OBJ + "_jogo"; VISTA = v; NOME = f"zq_{OBJ}_{v}_{q:02d}"; OBJS = [OBJ]; FIXO = globals().get("FIXO_Z", (V((-0.10, 0.0, 0.0)), V((0.10, 0.26, 0.26))))
        exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
