import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, foto; importlib.reload(V); importlib.reload(foto)
V.deformar(V.trazer()); print(V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M'])); print(V.esconder_pele())
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
foto.ver('v4_gola', G, '34', perto=((0, -0.02, 1.15), 0.45)); foto.ver('v4_gola_frente', G, 'frente', perto=((0, -0.02, 1.15), 0.45))
foto.ver('v4_gola_costas', G, '34c', perto=((0, 0.02, 1.15), 0.45))
