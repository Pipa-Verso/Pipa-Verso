# Apaga os bonecos de referência (REF_*), enquadra o viewport na rua da Lotérica em Material Preview.
import bpy, math
from mathutils import Vector, Euler
bpy.data.batch_remove([o for o in bpy.data.objects if o.name.startswith("REF_")])
motores = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
bpy.context.scene.render.engine = next(e for e in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT") if e in motores)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type != 'VIEW_3D': continue
        sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.clip_start = 0.1; sp.clip_end = 3000
        sp.overlay.show_overlays = True
        r3 = sp.region_3d; r3.view_perspective = 'PERSP'
        r3.view_location = Vector((-11.7, 84.0, 2.0)); r3.view_distance = 45
        r3.view_rotation = Euler((math.radians(65), 0, math.radians(0))).to_quaternion()
print("ok")
