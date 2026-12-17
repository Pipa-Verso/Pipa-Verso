import bpy
esq = bpy.data.objects['Esq_F']; gen = bpy.data.objects['Genies_teste']
for n in ('HipsBind', 'SpineBind', 'HeadBind', 'LeftFootBind', 'RightFootBind', 'LeftHandBind', 'RightHandBind', 'LeftArmTwist1Bind', 'FaceBind', 'LeftUpLegTwist1Bind'):
    a = esq.matrix_world @ esq.data.bones[n].head_local; b = gen.matrix_world @ gen.data.bones[n].head_local
    print('ENC', n, tuple(round(x, 3) for x in a), tuple(round(x, 3) for x in b))
print('ENC gen mw', [tuple(round(x, 3) for x in r) for r in gen.matrix_world])
