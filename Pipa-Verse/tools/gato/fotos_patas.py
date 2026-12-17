import bpy
from mathutils import Vector as V
arm = bpy.data.objects["Gato_rig"]; arm.hide_set(True)
OVERLAYS = False; SHADING = 'MATERIAL'
for vv in ("lado", "outro", "baixo", "rosto34"):
    COL="Gato"; VISTA=vv; NOME=f"patas_deitado_{vv}"; OBJS=["Gato"]; FIXO=(V((-0.1, -0.3, 0.0)), V((0.1, 0.2, 0.15)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
for pb in arm.pose.bones: pb.location = (0,0,0); pb.rotation_quaternion = (1,0,0,0)
bpy.context.view_layer.update()
for vv in ("lado", "rosto34"):
    COL="Gato"; VISTA=vv; NOME=f"patas_repouso_{vv}"; OBJS=["Gato"]; FIXO=(V((-0.1, -0.3, 0.0)), V((0.1, 0.25, 0.2)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
