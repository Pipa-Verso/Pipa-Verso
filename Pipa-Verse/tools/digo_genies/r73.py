# bonés do Digo: malha não reduzida -> textura original do catálogo serve; volta UV e material do catálogo
import bpy, numpy as np
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Bones_QuebradaStore.blend"
print(bpy.data.filepath)
for n in ('Bone_N1', 'Bone_N3'):
    with bpy.data.libraries.load(Q) as (a, b): b.objects = [n]
    src = b.objects[0]
    for alvo in (n + '_Digo', n + '_Digo_M'):
        o = bpy.data.objects[alvo]; me = o.data
        assert len(me.loops) == len(src.data.loops), (alvo, len(me.loops), len(src.data.loops))
        U = np.zeros(len(me.loops) * 2); src.data.uv_layers['map1'].data.foreach_get('uv', U)
        me.uv_layers['map1'].data.foreach_set('uv', U)
        me.materials.clear(); me.materials.append(src.data.materials[0])
        for p in me.polygons: p.material_index = 0
        print(alvo, 'material', src.data.materials[0].name)
    m_ = src.data; bpy.data.objects.remove(src)
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_mainfile(); print('salvo')
