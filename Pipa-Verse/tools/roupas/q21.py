import bpy, sys, importlib, os; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, detalhes, foto
for m in (camisa, calca, detalhes, jeans, foto): importlib.reload(m)
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Calcas_QuebradaStore.blend"
if os.path.basename(bpy.data.filepath) != 'Calcas_QuebradaStore.blend':
    bpy.ops.wm.save_mainfile()
    for c in [c for c in bpy.data.collections if c.name in ('Vitrine_Moletons', 'Moletons', 'Moletons_teste') or c.name.startswith('MLC_') or c.name.startswith('Ref_') and c.name != 'Ref_calca_social_F' and c.name != 'Ref_calca_social_M']:
        for o in list(c.objects): bpy.data.objects.remove(o)
        bpy.data.collections.remove(c)
    bpy.ops.wm.save_as_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
col = bpy.data.collections.get('Calcas') or bpy.data.collections.new('Calcas')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
old = bpy.data.objects.get('Calca_jeans_base')
if old: bpy.data.objects.remove(old)
o = camisa.objeto('Calca_jeans_base', jeans.montar(), 'Calcas', (0.12, 0.18, 0.32, 1))
print('JNS', len(o.data.vertices), 'vert', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
G = ['Corpo_F', 'Calcas']
foto.ver('q21_frente', G, 'frente', perto=((0, 0, 0.48), 1.05))
foto.ver('q21_costas', G, 'costas', perto=((0, 0, 0.48), 1.05))
foto.ver('q21_lado', G, 'lado', perto=((0, 0, 0.48), 1.05))
foto.ver('q21_cos', G, '34', perto=((0, 0, 0.78), 0.40))
foto.ver('q21_bolso', G, '34c', perto=((0.05, 0.05, 0.72), 0.40))
foto.ver('q21_barra', G, '34', perto=((0.06, 0, 0.12), 0.30))
bpy.ops.wm.save_mainfile()
