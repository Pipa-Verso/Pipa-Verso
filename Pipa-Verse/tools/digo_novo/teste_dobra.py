import bpy, sys, importlib, math
from mathutils import Matrix, Euler
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; pb = R.pose.bones
for b in pb: b.rotation_mode = 'XYZ'; b.matrix_basis = Matrix.Identity(4)
pb["LeftArm"].rotation_euler = Euler((0, 0, math.radians(-60)))
pb["LeftForeArm"].rotation_euler = Euler((0, 0, math.radians(-70)))
pb["RightUpLeg"].rotation_euler = Euler((math.radians(-50), 0, 0))
pb["RightLeg"].rotation_euler = Euler((math.radians(70), 0, 0))
pb["Head"].rotation_euler = Euler((0, 0, math.radians(30)))
bpy.context.view_layer.update()
foto_lib.render("02_dobra_frente", (0, 0, 0.82), 2.6, 0, 0)
foto_lib.render("02_dobra_34", (0, 0, 0.82), 2.6, 40, 10)
for b in pb: b.matrix_basis = Matrix.Identity(4)
