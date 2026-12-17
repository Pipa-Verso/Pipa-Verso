import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, conjuntos as CJ, foto
for m in (V, CJ, foto): importlib.reload(m)
ob = bpy.data.objects
print(V.ziper_reto(ob['Moletom_M5_Digo_M']))
print(V.calca_ate_tenis(ob['Calca_C1_Digo_M'])); print(V.calca_ate_tenis(ob['Calca_C4_Digo_M']))
for n in (2, 3):
    CJ.mostrar(n); G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', f'Digo_conj{n}']
    foto.ver(f'c{n}_5_pes', G, '34', perto=((0.0, -0.04, 0.12), 0.6)); foto.ver(f'c{n}_5_pes_l', G, 'lado', perto=((0.07, -0.02, 0.12), 0.45))
    foto.ver(f'c{n}_5_pes_c', G, 'costas', perto=((0.0, 0.02, 0.12), 0.6))
    if n == 2: foto.ver('c2_5_tronco', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0))
CJ.mostrar(0); bpy.ops.wm.save_mainfile()
