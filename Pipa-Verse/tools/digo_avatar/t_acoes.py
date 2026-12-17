import bpy
print(sorted(a.name for a in bpy.data.actions if 'APROVADA' in a.name))
r = bpy.data.objects['Digo_novo_rig']; print([ (b.name, b.use_deform) for b in r.data.bones if b.name in ('LeftArm','LeftArmTwist','head_end','headfront')])
