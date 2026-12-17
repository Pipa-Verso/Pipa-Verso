VISTA = 'bancada'
import bpy, os
from mathutils import Vector, Matrix
VISTA = globals().get("VISTA", "frente"); OUT = "D:/Pipa Verse/Pipa-Verse/tools/historia/casa/fotos_quintal"
sc = bpy.context.scene
cam = bpy.data.objects.get("cam_q") or bpy.data.objects.new("cam_q", bpy.data.cameras.new("cam_q"))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
cam.data.type = 'PERSP'; cam.data.lens = 18
pos, alvo = {"frente": ((-24.0, 42.7, 1.6), (-24.6, 47.0, 1.1)), "lado": ((-18.6, 43.0, 1.7), (-25.0, 46.4, 1.0)),
             "bancada": ((-23.6, 44.6, 1.45), (-24.3, 47.2, 0.9)), "alto": ((-17.8, 42.8, 3.2), (-25.5, 46.5, 0.6))}[VISTA]
pos = Vector(pos); cam.matrix_world = Matrix.Translation(pos) @ (Vector(alvo) - pos).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
sc.camera = cam
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            a.spaces[0].region_3d.view_perspective = 'CAMERA'; a.spaces[0].shading.type = 'MATERIAL'
            with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                sc.render.resolution_x, sc.render.resolution_y = 1100, 700
                sc.render.filepath = OUT + f"/of_{VISTA}.png"; bpy.ops.render.opengl(write_still=True, view_context=True)
            break
print("ok", VISTA)
