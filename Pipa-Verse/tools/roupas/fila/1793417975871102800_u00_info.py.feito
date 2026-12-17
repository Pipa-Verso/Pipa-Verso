import bpy
print('arquivo', bpy.data.filepath)
print('esq', [o.name for o in bpy.data.objects if o.name.startswith('Esq_')])
print('corpos', [c.name for c in bpy.data.collections if c.name.startswith('Corpo_')])
print('refs', sorted(o.name for o in bpy.data.objects if 'Ref' in o.name)[:80])
for n in ['A1_Jaqueta','A1_Jaqueta_M','A3_Saia_rosa','A3_Short_forro_rosa_M']:
    o=bpy.data.objects.get(n); print(n, o and (o.users_collection[0].name, [m.type+':'+(m.object.name if getattr(m,'object',None) else '-') for m in o.modifiers], o.parent and o.parent.name, len(o.vertex_groups), len(o.data.materials)))
