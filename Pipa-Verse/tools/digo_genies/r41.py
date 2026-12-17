import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v21_manga', G, 'frente', perto=((0.26, 0.0, 1.02), 0.45)); foto.ver('v21_manga_e', G, '34', perto=((-0.26, 0.0, 1.02), 0.45)); foto.ver('v21_manga_costas', G, 'costas', perto=((0.26, 0.05, 1.02), 0.45))
