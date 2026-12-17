import bpy
from mathutils import Vector
arm = bpy.data.objects["Galinha_rig"]; sc = bpy.context.scene; ACAO = globals().get("ACAO", "andar")
arm.animation_data.action = bpy.data.actions[ACAO]
QS = globals().get("QS", [0, 3, 6, 9, 12, 15]); VISTA_ = globals().get("VISTA_", "lado")
for q in QS:
    sc.frame_set(q); bpy.context.view_layer.update()
    COL="Galinha"; VISTA=VISTA_; NOME=f"{ACAO}_{VISTA_}_{q:02d}"; OBJS=["Galinha"]; FIXO=(Vector((-0.13,-0.25,0.0)), Vector((0.13,0.25,0.47)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\galinha\foto.py", encoding="utf-8").read())
