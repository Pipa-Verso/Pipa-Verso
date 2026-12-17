import bpy, sys, importlib, os; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP
for m in (pesos, P, preparar, AP): importlib.reload(m)
bk = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/Conjuntos_Ali_antes_A1_pernas_2026-10-30.blend"
if not os.path.exists(bk): bpy.ops.wm.save_as_mainfile(filepath=bk, copy=True)
print('backup', os.path.exists(bk))
for n in ('A1_Calca', 'A6_Calca', 'A11_Moletom', 'A11_Moletom_Verde', 'A11_Moletom_Amarelo'):
    print('ANTES', n, AP.medir_dentro(n, 'F', ('passo', 'agachar')))
