import bpy
from mathutils import Vector
arm = bpy.data.objects["Gato_rig"]; arm.animation_data.action = bpy.data.actions["parado"]
OVERLAYS = False; SHADING = 'MATERIAL'
for q in (21, 25):
    bpy.context.scene.frame_set(q); bpy.context.view_layer.update()
    COL="Gato"; VISTA="lado"; NOME=f"orelha_{q}"; OBJS=["Gato"]; FIXO=(Vector((-0.06, -0.33, 0.24)), Vector((0.06, -0.16, 0.38)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
