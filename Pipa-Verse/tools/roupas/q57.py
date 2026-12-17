import bpy, sys, importlib, os; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, foto
for m in (P, foto): importlib.reload(m)
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/"
for arq, nome, perto in (('Moletons_QuebradaStore.blend', 'Moletom_M6', ((0, -0.02, 0.95), 1.5)), ('Calcas_QuebradaStore.blend', 'Calca_C3', ((0, -0.02, 0.50), 1.3)),
                         ('Bermudas_QuebradaStore.blend', 'Bermuda_B2', ((0, -0.02, 0.55), 1.1)), ('Tenis_QuebradaStore.blend', 'Tenis_T1', ((0.0, -0.05, 0.08), 0.6))):
    if os.path.normpath(bpy.data.filepath) != os.path.normpath(Q + arq):
        bpy.ops.wm.save_mainfile(); bpy.ops.wm.open_mainfile(filepath=Q + arq)
    importlib.reload(foto); sc = bpy.context.scene; foto.hdri()
    for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
    tmp = bpy.data.collections.get('Foto_peca') or bpy.data.collections.new('Foto_peca')
    if tmp.name not in sc.collection.children: sc.collection.children.link(tmp)
    o = bpy.data.objects[nome]
    if o.name not in tmp.objects: tmp.objects.link(o)
    o.hide_viewport = o.hide_render = False
    esq = bpy.data.objects['Esq_F']
    for ps in ('bracos_cima', 'passo', 'agachar'):
        P.aplicar(esq, ps); foto.ver(f'q57_{nome}_{ps}', ['Corpo_F', 'Foto_peca'], '34', perto=perto)
    P.zerar(esq); tmp.objects.unlink(o); sc.collection.children.unlink(tmp)
    print('FOTO', nome)
