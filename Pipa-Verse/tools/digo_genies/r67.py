import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V, camiseta_limpa as CL, bone_digo as BD, conjuntos as CJ, foto, uv_fora
for m in (V, CL, BD, CJ, foto, uv_fora): importlib.reload(m)
ob = bpy.data.objects
# conjunto 1: camiseta Q1 + bermuda B2 + boné N1
print(V.folga_pescoco(ob['Camiseta_Q1_M_D1']))
print(CL.fazer(ob['Camiseta_Q1_M_D1'], baixo='Bermuda_B2_M_D1'))
print(V.cordoes(baixo='Bermuda_B2_M_D1', cima='Camiseta_Q1_M_D1')); print(V.bermuda_sob_camiseta(baixo='Bermuda_B2_M_D1', cima='Camiseta_Q1_M_D1'))
print(BD.encaixar(ob['Bone_N1_M_D1']))
CJ.mostrar(1)
G = ['Digo_genies', 'Digo_cabeca', 'Digo_roupas', 'Digo_conj1']
for v in ('frente', '34', 'costas', 'lado2'): foto.ver('c1_1_' + v, G, v)
foto.ver('c1_1_bone', G, '34', perto=((0.0, 0.0, 1.42), 0.45)); foto.ver('c1_1_bone_f', G, 'frente', perto=((0.0, 0.0, 1.40), 0.45))
foto.ver('c1_1_tronco', G, 'frente', perto=((0.0, 0.0, 0.88), 1.0))
bpy.ops.wm.save_mainfile()
