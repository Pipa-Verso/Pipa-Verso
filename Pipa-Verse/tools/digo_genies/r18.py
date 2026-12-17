import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v5_manga_costas', G, 'costas', perto=((0.24, 0.0, 1.02), 0.4)); foto.ver('v5_barriga', G, '34', perto=((0.0, -0.1, 0.85), 0.35))
