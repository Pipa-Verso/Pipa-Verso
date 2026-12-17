import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, foto; importlib.reload(V); importlib.reload(foto)
print(V.esconder_pele())
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', 'costas', '34', 'lado2'): foto.ver('v3_' + v, G, v)
foto.ver('v3_gola', G, '34', perto=((0, -0.02, 1.15), 0.45)); foto.ver('v3_gola_costas', G, '34c', perto=((0, 0.02, 1.15), 0.45))
foto.ver('v3_pes', G, '34', perto=((0, -0.04, 0.12), 0.6)); foto.ver('v3_bermuda', G, '34', perto=((0, -0.02, 0.55), 0.8))
