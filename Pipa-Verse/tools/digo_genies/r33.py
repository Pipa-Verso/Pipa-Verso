import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, foto; importlib.reload(V); importlib.reload(foto)
V.deformar(V.trazer()); print(V.folga_pescoco(bpy.data.objects['Camiseta_Digo_M']))
print(V.ajustar_camiseta(bpy.data.objects['Camiseta_Digo_M']))
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', 'costas', 'lado2', '34'): foto.ver('v9_' + v, G, v)
foto.ver('v9_manga', G, 'frente', perto=((0.26, 0.0, 1.02), 0.45)); foto.ver('v9_manga_costas', G, 'costas', perto=((0.26, 0.0, 1.02), 0.45)); foto.ver('v9_barra', G, 'frente', perto=((0, 0.0, 0.70), 0.6)); foto.ver('v9_barra_lado', G, 'lado', perto=((0, 0.0, 0.72), 0.6))
