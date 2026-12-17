import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, foto; importlib.reload(V); importlib.reload(foto)
o = bpy.data.objects['Camiseta_Digo_M']
print(V.ajustar_camiseta(o))
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas']
for v in ('frente', 'costas', 'lado2', '34'): foto.ver('v8_' + v, G, v)
foto.ver('v8_manga', G, 'frente', perto=((0.26, 0.0, 1.02), 0.45)); foto.ver('v8_barra', G, '34', perto=((0, 0.0, 0.70), 0.7))
