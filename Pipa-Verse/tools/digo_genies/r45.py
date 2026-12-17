import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v25_barra_frente', G, 'frente', perto=((0.0, 0.0, 0.70), 0.9)); foto.ver('v25_barra_costas', G, 'costas', perto=((0.0, 0.0, 0.70), 0.9))
foto.ver('v25_barra_34', G, '34', perto=((0.0, 0.0, 0.70), 0.9)); foto.ver('v25_barra_34c', G, '34c', perto=((0.0, 0.0, 0.70), 0.9))
