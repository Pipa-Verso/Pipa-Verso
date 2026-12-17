import bpy
from mathutils import Matrix, Vector
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
SK = bpy.data.objects['Skate']; M0 = Matrix(SK['SK_M0'])
arm.animation_data.action = bpy.data.actions['sk_pegar']; SK.animation_data.action = bpy.data.actions['sk_pegar_skate']; sc.frame_set(45); upd()
R = (SK.matrix_world @ M0.inverted()).to_3x3().normalized(); T = SK.matrix_world @ M0.inverted()
eixo = (PH('RightHandMiddle1') - PH('RightHand')).normalized(); larg = PH('RightHandIndex1') - PH('RightHandPinky1'); palma = (-eixo.cross(larg)).normalized()
X = R @ Vector((1, 0, 0)); Z = R @ Vector((0, 0, 1)); Y = R @ Vector((0, 1, 0))
print("palma·X(para dentro do shape)", round(palma.dot(X), 2), "palma·Z(lixa)", round(palma.dot(Z), 2), "palma·Y", round(palma.dot(Y), 2))
print("dedos·(-Z rodas)", round(eixo.dot(-Z), 2), "dedos·X", round(eixo.dot(X), 2), "dedos·Y", round(eixo.dot(Y), 2))
grip = T @ Vector((-0.0792 - 0.0877, -0.14, 0.053)); print("pulso → borda (no shape): X", round((PH('RightHand') - grip).dot(X) * 100, 1), "Z", round((PH('RightHand') - grip).dot(Z) * 100, 1), "Y", round((PH('RightHand') - grip).dot(Y) * 100, 1), "cm")
