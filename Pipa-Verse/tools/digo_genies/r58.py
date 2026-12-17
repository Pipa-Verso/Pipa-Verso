import bpy, sys, importlib, os, glob
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import roupas_digo as R, pesos, poses, preparar as PR
for m in (R, pesos, poses, PR): importlib.reload(m)
print(bpy.data.filepath)
R.bermuda_base()
R.tudo(('Camiseta_Digo', 'Bermuda_Digo', 'Tenis_Digo'))     # malha cheia -> assar
R.meia()
colm = pesos.colecao('Digo_roupas_M')
for nome, ref, tipo in (('Camiseta_Digo', 'Ref_camisa_social_F_0_roupa', 'cima'), ('Bermuda_Digo', 'Ref_calca_social_F_0_roupa', 'baixo'),
                        ('Tenis_Digo', 'Ref_tenis_F_0_roupa', 'pe'), ('Meia_Digo', 'Ref_calca_social_F_0_roupa', 'baixo')):
    a, d = PR.preparar(nome, ref, tipo, colm); print('PREP', nome, a, '->', d)
for f in glob.glob(r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/*_Digo_*_antes.png"): os.remove(f)
bpy.ops.wm.save_mainfile(); print('salvo')
