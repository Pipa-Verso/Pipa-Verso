# 30/10: cópias do Digo das peças do catálogo (Quebrada Store), reassadas NA MALHA JÁ REDUZIDA (a do jogo): assadas na
# malha cheia e reduzidas depois, listras e estampas entortavam. Mesmas configurações de textura da sessão de roupas.
import bpy, sys, importlib, os, glob, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, roupas_digo as R
for m in (tx, R): importlib.reload(m)
print(bpy.data.filepath)
Q = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/"
PECAS = [('Camisetas_QuebradaStore.blend', 'Camiseta_Q1', tx.QS[1]), ('Bermudas_QuebradaStore.blend', 'Bermuda_B2', tx.BM[2]),
         ('Bones_QuebradaStore.blend', 'Bone_N1', tx.BN[1]), ('Moletons_QuebradaStore.blend', 'Moletom_M5', tx.ML[5]),
         ('Calcas_QuebradaStore.blend', 'Calca_C1', tx.JN[1]), ('Camisetas_QuebradaStore.blend', 'Camiseta_Q3', tx.QS[3]),
         ('Bones_QuebradaStore.blend', 'Bone_N3', tx.BN[3]), ('Calcas_QuebradaStore.blend', 'Calca_C4', tx.JN[4])]
col = bpy.data.collections.get('Digo_extras') or bpy.data.collections.new('Digo_extras')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
colm = bpy.data.collections.get('Digo_extras_M') or bpy.data.collections.new('Digo_extras_M')
if colm.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(colm)
so = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else None
for arq, nome, cfg in PECAS:
    if so and nome not in so: continue
    nd, ndm = nome + '_Digo', nome + '_Digo_M'
    for n in (nd, ndm):
        o = bpy.data.objects.get(n)
        if o: bpy.data.objects.remove(o)
    with bpy.data.libraries.load(Q + arq) as (a, b): b.objects = [nome, nome + '_M']
    f, m = b.objects
    f.name = nd; m.name = ndm; f.data = f.data.copy(); m.data = m.data.copy()
    col.objects.link(f); colm.objects.link(m)
    esq_f = bpy.data.objects.get('Esq_F'); esq_m = bpy.data.objects.get('Esq_M')
    for ob_, esq in ((f, esq_f), (m, esq_m)):
        for md in ob_.modifiers:
            if md.type == 'ARMATURE': md.object = esq
        if ob_.parent is None or ob_.parent.name not in ('Esq_F', 'Esq_M'):
            mw = ob_.matrix_world.copy(); ob_.parent = esq; ob_.matrix_world = mw
    for md in f.modifiers: md.show_viewport = md.show_render = False
    for md in m.modifiers: md.show_viewport = md.show_render = False
    f.data.materials.clear()
    tx.fazer(nd, cfg)
    for md in f.modifiers: md.show_viewport = md.show_render = True
    for md in m.modifiers: md.show_viewport = md.show_render = True
    U = np.zeros(len(f.data.loops) * 2); f.data.uv_layers['map1'].data.foreach_get('uv', U)
    m.data.uv_layers['map1'].data.foreach_set('uv', U); m.data.materials.clear(); m.data.materials.append(f.data.materials[0])
    for p in m.data.polygons: p.material_index = 0
    print('PRONTA', nd, len(f.data.polygons), 'faces')
for f_ in glob.glob(r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/*_Digo_*_antes.png"):
    if any(k in f_ for k in ('Q1', 'B2', 'N1', 'M5', 'C1', 'Q3', 'N3', 'C4')): os.remove(f_)
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_mainfile(); print('salvo')
