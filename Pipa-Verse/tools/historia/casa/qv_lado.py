VISTA = 'lado'
import bpy, math, os
from mathutils import Vector, Matrix
VISTA = globals().get("VISTA", "cima"); OUT = "D:/Pipa Verse/Pipa-Verse/tools/historia/casa/fotos_quintal"
os.makedirs(OUT, exist_ok=True)
sc = bpy.context.scene
cam = bpy.data.objects.get("cam_q") or bpy.data.objects.new("cam_q", bpy.data.cameras.new("cam_q"))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
C = Vector((-22.7, 44.0, 0.0))
if VISTA == "cima":
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 46; cam.location = C + Vector((0, 0, 60)); cam.rotation_euler = (0, 0, 0)
else:
    cam.data.type = 'PERSP'; cam.data.lens = 24
    pos = {"tras": C + Vector((0, -20, 12)), "lado": C + Vector((18, -8, 9))}[VISTA]
    cam.matrix_world = Matrix.Translation(pos) @ (C + Vector((0, 4, 2)) - pos).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
cam.data.clip_end = 500
sc.camera = cam
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            a.spaces[0].region_3d.view_perspective = 'CAMERA'; a.spaces[0].shading.type = 'MATERIAL'; a.spaces[0].clip_end = 500
            with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                sc.render.resolution_x, sc.render.resolution_y = 1000, 1000 if VISTA == "cima" else 700
                sc.render.filepath = OUT + f"/{VISTA}.png"; bpy.ops.render.opengl(write_still=True, view_context=True)
            break
print("ok", VISTA)
