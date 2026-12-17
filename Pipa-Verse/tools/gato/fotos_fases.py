import bpy
from mathutils import Vector
arm = bpy.data.objects["Gato_rig"]; sc = bpy.context.scene; ACAO = globals().get("ACAO", "andar"); arm.animation_data.action = bpy.data.actions[ACAO]
QS = globals().get("QS", [0, 3, 6, 9, 12, 15]); VISTA_ = globals().get("VISTA_", "lado")
arm.hide_set(globals().get("SEM_OSSOS", True))
for q in QS:
    sc.frame_set(q); bpy.context.view_layer.update()
    OVERLAYS = False; SHADING = 'MATERIAL'
    COL="Gato"; VISTA=VISTA_; NOME=f"{ACAO}_{VISTA_}_{q:02d}"; OBJS=["Gato"]; FIXO=(Vector((-0.1, -0.33, 0.0)), Vector((0.1, 0.42, 0.38)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
