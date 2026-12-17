import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, camiseta_limpa as CL, bone_digo as BD, conjuntos as CJ, foto
for m in (V, CL, BD, CJ, foto): importlib.reload(m)
ob = bpy.data.objects
o = ob['Camiseta_Q1_M_D1']
V.deformar([o]); print(V.alisar_deformacao(o)); print(V.folga_pescoco(o)); print(CL.fazer(o, baixo='Bermuda_B2_M_D1'))
CJ.mostrar(1)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Digo_conj1']
foto.ver('c1_2_tronco', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0)); foto.ver('c1_2_tronco_c', G, 'costas', perto=((0.0, 0.0, 0.88), 1.0))
