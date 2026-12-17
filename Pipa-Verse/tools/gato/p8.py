import bpy
from mathutils import Vector
arm = bpy.data.objects["Gato_rig"]; arm.animation_data.action = bpy.data.actions["andar"]; bpy.context.scene.frame_set(9); bpy.context.view_layer.update()
OVERLAYS = False; SHADING = 'MATERIAL'
for v in ("baixo", "outro"):
    COL="Gato"; VISTA=v; NOME="q9_" + v; OBJS=["Gato"]; FIXO=(Vector((-0.1, -0.15, 0.05)), Vector((0.1, 0.2, 0.25)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
