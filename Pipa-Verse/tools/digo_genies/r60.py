import bpy, sys, importlib, shutil
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', '34', 'costas', 'lado2', '34c'): foto.ver('v47_inteiro_' + v, G, v)
foto.ver('v47_barra_costas2', G, 'costas', perto=((0.0, 0.0, 0.70), 0.9))
bpy.ops.wm.save_mainfile(); shutil.copy(bpy.data.filepath, bpy.data.filepath.replace('.blend', '_v12_camiseta_limpa_2026-10-30.blend'))
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Esqueleto_Esq_Digo_genies')
