import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/"
for arq, n in (('Camisetas_QuebradaStore.blend', 'Camiseta_Q1'), ('Camisetas_QuebradaStore.blend', 'Camiseta_Q3'), ('Moletons_QuebradaStore.blend', 'Moletom_M5'),
               ('Calcas_QuebradaStore.blend', 'Calca_C1'), ('Calcas_QuebradaStore.blend', 'Calca_C4'), ('Bermudas_QuebradaStore.blend', 'Bermuda_B2'), ('Bones_QuebradaStore.blend', 'Bone_N1'), ('Bones_QuebradaStore.blend', 'Bone_N3')):
    with bpy.data.libraries.load(Q + arq) as (a, b): b.objects = [n, n + '_M']
    f, m = b.objects[0].data, b.objects[1].data
    if len(f.loops) != len(m.loops): print(n, 'topologia diferente', len(f.loops), len(m.loops))
    else:
        U = np.zeros(len(f.loops) * 2); f.uv_layers['map1'].data.foreach_get('uv', U); W = np.zeros(len(m.loops) * 2); m.uv_layers['map1'].data.foreach_get('uv', W)
        print(n, 'UV F x M diferença máx', round(float(np.abs(U - W).max()), 4))
    for x in b.objects: me_ = x.data; bpy.data.objects.remove(x); bpy.data.meshes.remove(me_)
