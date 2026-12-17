import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, conjuntos as CJ, foto
for m in (V, CJ, foto): importlib.reload(m)
mol = bpy.data.objects['Moletom_M5_Digo_M']
r = V.dobras_frente(mol); print('antes', [(round(a,1), [round(x,3) for x in c]) for a, c, k in r[:8]])
print(V.alisar_frente(mol)); print(V.bolsos_no_painel(mol)); print(V.ziper_reto(mol))
r = V.dobras_frente(mol); print('depois', [(round(a,1), [round(x,3) for x in c]) for a, c, k in r[:8]])
CJ.mostrar(2); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Digo_conj2']
foto.ver('c2_22_tronco', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0)); foto.ver('c2_22_ziper', G, '34', perto=((0.0, -0.1, 0.78), 0.4))
CJ.mostrar(0)
