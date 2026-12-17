import bpy, sys, importlib, os, glob
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies"); sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import roupas_digo as R, pesos, preparar as PR
for m in (R, pesos, PR): importlib.reload(m)
R.meia(); print(PR.preparar('Meia_Digo', 'Ref_calca_social_F_0_roupa', 'baixo', pesos.colecao('Digo_roupas_M')))
for f in glob.glob(r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/Meia_Digo_*_antes.png"): os.remove(f)
bpy.ops.wm.save_mainfile(); print('salvo')
