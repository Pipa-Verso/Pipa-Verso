import bpy
for n in range(1, 7):
    c = bpy.data.collections.get(f'CLC_{n}')
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
for n in ('T_jeans',):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
c = bpy.data.collections.get('Calcas_teste')
if c: bpy.data.collections.remove(c)
print('limpo')
