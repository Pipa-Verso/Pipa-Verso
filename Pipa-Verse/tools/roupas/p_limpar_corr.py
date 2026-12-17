import bpy, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P
for n in ('Camisa_gari', 'Camisa_gari_M', 'Camisa_policial', 'Camisa_policial_M'):
    o = bpy.data.objects[n]
    if o.data.shape_keys:
        for k in list(o.data.shape_keys.key_blocks)[::-1]: o.shape_key_remove(k)
    print('LIMPO', n, o.data.shape_keys)
for e in ('Esq_F', 'Esq_M'): P.zerar(bpy.data.objects[e])
lc = bpy.context.view_layer.layer_collection.children.get('Teste_Anim'); lc.hide_viewport = True
bpy.ops.wm.save_mainfile(); print('salvo')
