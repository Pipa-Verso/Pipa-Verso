import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos; importlib.reload(pesos)
gm = pesos.colecao('Gari_M'); pf = pesos.colecao('Policial_F'); pol = bpy.data.collections['Policial']
for n in ('Camisa_policial', 'Calca_policial', 'Bone_policial'):
    o = bpy.data.objects[n]; o.parent = None; o.location = (0, 0, 0)
    for c in list(o.users_collection): c.objects.unlink(o)
    pf.objects.link(o)
for n in ('Camisa_gari', 'Calca_gari', 'Bone_gari'):
    print(n, 'sem peso', pesos.fazer(n, 'F', 'M', gm))
for n in ('Camisa_policial', 'Calca_policial', 'Bone_policial'):
    print(n, 'sem peso', pesos.fazer(n, 'F', 'M', pol))
for o in list(gm.objects) + list(pol.objects) + list(pf.objects) + list(bpy.data.collections['Gari'].objects):
    print('OBJ', o.name, [c.name for c in o.users_collection], o.parent.name if o.parent else None, tuple(round(x, 3) for x in o.matrix_world.translation), len(o.vertex_groups), [g.name for g in o.vertex_groups][:6])
