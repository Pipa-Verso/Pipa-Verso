import bpy
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/"
for arq in ('Camisetas_QuebradaStore.blend', 'Bermudas_QuebradaStore.blend', 'Tenis_QuebradaStore.blend'):
    with bpy.data.libraries.load(Q + arq) as (a, b):
        print(arq, 'COL', a.collections)
        print('  OBJ', [o for o in a.objects if not o.startswith('Corpo')][:80])
print(bpy.data.filepath)
