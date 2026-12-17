import bpy, sys
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP
for t in ('Blusa', 'Short'):
    b = bpy.data.objects[f'{t}_C1']
    for i in range(1, 6):
        o = bpy.data.objects[f'{t}_C{i}']
        print(o.name, 'data', o.data.name, 'users', o.data.users, 'link', [s.link for s in o.material_slots], 'loc', tuple(round(x, 3) for x in o.matrix_world.translation), 'mesma', AP.mesma_malha(b, o))
print('Blusas_M?', bpy.data.collections.get('Blusas_M'), bpy.data.collections.get('Shorts_M'))
