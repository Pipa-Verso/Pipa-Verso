import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, foto; importlib.reload(V); importlib.reload(foto)
V.deformar(V.trazer()); print(V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M']))
print(V.simular_camiseta(bpy.data.objects['Camiseta_Digo_M']))
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', 'costas', 'lado2', '34'): foto.ver('v17_' + v, G, v)
foto.ver('v17_manga', G, 'frente', perto=((0.26, 0.0, 1.02), 0.45)); foto.ver('v17_barra', G, 'frente', perto=((0, 0.0, 0.70), 0.6)); foto.ver('v17_gola', G, '34', perto=((0, -0.02, 1.15), 0.45)); foto.ver('v17_manga_costas', G, 'costas', perto=((0.26, 0.05, 1.02), 0.4)); foto.ver('v17_barra_lado', G, '34', perto=((0.12, -0.05, 0.66), 0.4))
