import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
for o in bpy.data.collections['Cand_lilac_crop'].objects: o.location = (0, 0, 0)
v = bpy.data.collections.get('Ver') or bpy.data.collections.new('Ver')
if v.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(v)
for o in list(v.objects): v.objects.unlink(o)
for o in bpy.data.collections['Cand_lilac_crop'].objects: v.objects.link(o)
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.get('papel') == 'roupa'
print([ (o.name, o.hide_viewport) for o in bpy.data.collections['Corpo_F'].objects][:3])
for vista in ('frente', 'lado', '34'):
    foto.ver('g3_lilac_' + vista, ['Corpo_F', 'Ver'], vista, perto=((0, 0, 1.0), 1.1))
z = [ (o.matrix_world @ p.co).z for o in v.objects for p in o.data.vertices]
print('lilac z', min(z), max(z))
