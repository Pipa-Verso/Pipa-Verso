import bpy
arm = bpy.data.objects['Esq_F']
for b in arm.data.bones:
    print(b.name, tuple(round(x,3) for x in b.head_local), b.parent.name if b.parent else '-')
