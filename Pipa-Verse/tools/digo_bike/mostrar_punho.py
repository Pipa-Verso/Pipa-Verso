# Deixa na tela: Digo parado (sem ação, fora da bike), as duas mãos em punho, câmera na mão esquerda.
import bpy, math
from mathutils import Euler, Matrix, Vector
N = bpy.data.objects["Digo_genies"]; C = bpy.data.objects["Digo_corpo"]
C.hide_set(False)
N["acao_guardada"] = N.animation_data.action.name if N.animation_data and N.animation_data.action else ""
N.animation_data.action = None
N["pos_bike"] = list(N.matrix_world.translation); N.matrix_world = Matrix.Translation((0, 0, 0))
for pb in N.pose.bones: pb.matrix_basis = Matrix.Identity(4)
for L in ("Left", "Right"):
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k, a in ((1, 70), (2, 90), (3, 60)):
            pb = N.pose.bones[f"{L}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
    for k, a in ((1, 20), (2, 40), (3, 40)):
        pb = N.pose.bones[f"{L}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
bpy.context.view_layer.update()
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            r3 = a.spaces[0].region_3d; a.spaces[0].overlay.show_bones = False
            r3.view_location = N.matrix_world @ N.pose.bones["LeftHandMiddle1"].head
            r3.view_rotation = Euler((math.radians(70), 0, math.radians(30))).to_quaternion(); r3.view_distance = 0.6
print("punho na tela")
