import bpy
a = bpy.data.objects['Esq_F']
for n in ('LeftUpLegTwist1Bind', 'RightUpLegTwist1Bind', 'LeftArmTwist1Bind'): print('LADO', n, tuple(round(x, 3) for x in a.data.bones[n].head_local))
