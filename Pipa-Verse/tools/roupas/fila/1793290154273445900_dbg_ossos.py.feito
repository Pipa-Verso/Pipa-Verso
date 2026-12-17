import bpy
a = bpy.data.objects['Esq_F']
for b in a.data.bones: print('B', b.name, b.parent.name if b.parent else None)
pb = a.pose.bones['LeftArmTwist1Bind'] if 'LeftArmTwist1Bind' in a.pose.bones else None
print('constr', [(c.type, getattr(c,'subtarget','')) for c in pb.constraints] if pb else None)
