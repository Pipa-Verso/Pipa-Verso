import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
for im in bpy.data.images:
    if im.filepath and 'Bermuda_Digo' in im.filepath: im.reload(); print('recarregada', im.name)
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v5_bermuda_costas', G, 'costas', perto=((0, 0.0, 0.6), 0.7)); foto.ver('v5_bermuda_frente', G, 'frente', perto=((0, 0.0, 0.6), 0.7))
