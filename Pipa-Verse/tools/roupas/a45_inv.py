import bpy
print(bpy.data.filepath)
for c in bpy.data.collections: print('COL', c.name, len(c.objects), [o.name for o in c.objects][:12])
for n in ('LT1_guide','LT2_guide','LB1_guide','Esq_F'):
    o=bpy.data.objects.get(n); print(n, o and o.type, o and [round(x,3) for x in o.dimensions])
for o in bpy.data.collections['Corpo_F'].objects: print(o.name, o.get('papel'), o.type)
