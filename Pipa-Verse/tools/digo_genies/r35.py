import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v16_manga_costas', G, 'costas', perto=((0.26, 0.05, 1.02), 0.4)); foto.ver('v16_barra_lado', G, '34', perto=((0.12, -0.05, 0.66), 0.4))
