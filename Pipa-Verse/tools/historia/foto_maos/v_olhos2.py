VISTA = 'olhos2'
# foto do viewport (OpenGL) de um ponto de vista: VISTA = "lado" | "olhos" | "cima" | "frente"; grava em fotos/<VISTA>.png
import bpy, math, os
from mathutils import Vector, Matrix
VISTA = globals().get("VISTA", "lado")
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
os.makedirs(AQUI + "/fotos", exist_ok=True)
sc = bpy.context.scene; sc.frame_set(globals().get("QUADRO", 0))
foto = bpy.data.objects["foto_ref"]; G = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
c = foto.matrix_world.translation
cab = G.matrix_world @ G.pose.bones["Head"].head
cam = bpy.data.objects.get("cam_ver")
if cam is None:
    cam = bpy.data.objects.new("cam_ver", bpy.data.cameras.new("cam_ver")); sc.collection.objects.link(cam)
cam.data.lens = 35
if VISTA == "olhos2":
    pos = cab + Vector((0, 0, 0.09)) + (c - cab).normalized() * 0.1
    cam.data.lens = 22
elif VISTA == "olhos":
    pos = cab + (c - cab).normalized() * 0.0 + Vector((0, 0, 0.08)) + (c - cab).normalized() * 0.05
    cam.data.lens = 24
elif VISTA == "lado": pos = c + Vector((0.9, 0, 0.05))
elif VISTA == "frente": pos = c + (c - cab).normalized() * 0.9 + Vector((0, 0, 0.1))
elif VISTA.startswith("mao") or VISTA.startswith("pinca"):
    m = G.matrix_world @ G.pose.bones["RightHand"].head; c = m + (c - m) * (0.75 if VISTA.startswith("pinca") else 0.4)
    d = {"mao": Vector((-0.35, -0.25, 0.15)), "mao2": Vector((0.3, -0.3, 0.1)), "mao3": Vector((0.0, 0.1, 0.4)), "pinca": Vector((-0.12, -0.10, 0.03)), "pinca2": Vector((0.10, -0.12, 0.02))}[VISTA]
    pos = c + d
else: pos = c + Vector((0.05, 0, 0.8))
cam.matrix_world = Matrix.Translation(pos) @ (c - pos).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
sc.camera = cam
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            a.spaces[0].region_3d.view_perspective = 'CAMERA'; a.spaces[0].shading.type = 'MATERIAL'
            with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                sc.render.resolution_x, sc.render.resolution_y = 900, 700
                sc.render.filepath = AQUI + f"/fotos/{VISTA}.png"
                bpy.ops.render.opengl(write_still=True, view_context=True)
            break
print("foto", VISTA)
