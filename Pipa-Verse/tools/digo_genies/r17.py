import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', 'costas', '34', 'lado2'): foto.ver('v4_' + v, G, v)
foto.ver('v4_pes', G, '34', perto=((0, -0.04, 0.12), 0.6)); foto.ver('v4_bermuda', G, '34', perto=((0, -0.02, 0.55), 0.8)); foto.ver('v4_cintura', G, 'lado2', perto=((0, 0.0, 0.72), 0.6))
