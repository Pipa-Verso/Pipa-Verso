import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
for im in bpy.data.images:
    if im.filepath and any(k in im.filepath for k in ('Camiseta_Digo', 'Bermuda_Digo', 'Meia_Digo', 'Tenis_Digo')): im.reload()
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v39_barra_frente', G, 'frente', perto=((0.0, 0.0, 0.80), 0.9)); foto.ver('v39_34c', G, '34c', perto=((0.0, 0.0, 0.80), 0.9))
