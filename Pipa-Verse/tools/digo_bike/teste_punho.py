# Teste da mão: Digo em repouso (sem ação), mão aberta e punho fechado (MCP 70°, PIP 90°, DIP 60°, polegar dobrado).
import bpy, math
from mathutils import Euler, Matrix
N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]; sc = bpy.context.scene
C.hide_set(False)
acao = N.animation_data.action if N.animation_data else None
N.animation_data.action = None
salvo = N.matrix_world.copy(); N.matrix_world = Matrix.Translation((0, 0, 0))
for pb in N.pose.bones: pb.matrix_basis = Matrix.Identity(4)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
reg = next(r for r in area.regions if r.type == 'WINDOW'); r3 = area.spaces[0].region_3d
area.spaces[0].overlay.show_bones = False; area.spaces[0].shading.type = 'MATERIAL'
sc.render.resolution_x, sc.render.resolution_y = 900, 900
def foto(nome, L):
    bpy.context.view_layer.update()
    c = N.matrix_world @ N.pose.bones[f"{L}HandMiddle1"].head
    for vista, rot in (("dorso", (0, 0, 0)), ("palma", (180, 0, 0)), ("lado", (90, 0, 90 if L == "Left" else -90)), ("frente", (90, 0, 0))):
        r3.view_location = c; r3.view_rotation = Euler([math.radians(x) for x in rot]).to_quaternion(); r3.view_distance = 0.32
        sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\digo_bike\fotos\punho_{nome}_{L}_{vista}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
for L in ("Left",):
    foto("aberta", L)
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k, a in ((1, 70), (2, 90), (3, 60)):
            pb = N.pose.bones[f"{L}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
    for k, a in ((1, 20), (2, 40), (3, 40)):
        pb = N.pose.bones[f"{L}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
    foto("punho", L)
for pb in N.pose.bones: pb.rotation_mode = 'QUATERNION'; pb.matrix_basis = Matrix.Identity(4)
N.matrix_world = salvo; N.animation_data.action = acao; sc.frame_set(0)
C.hide_set(True)
print("ok")
