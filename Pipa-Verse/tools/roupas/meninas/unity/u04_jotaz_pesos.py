# 31/10/2026 — conjuntos Jotaz das meninas (Blusa_C1..C5, Short_C1..C5): pesos + versão _M como nas peças do AliExpress
# (ali_pesos.processar: ≤ 7.500 tri, pesos do molde do catálogo + corpo, pernas separadas, _M no Esq_M). As 5 cores de cada
# peça têm a MESMA malha e UV (mesma_malha = True): prepara a C1 e as outras viram cópias com o próprio material (variante).
import bpy, sys, os, shutil, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/Conjuntos_Jotaz.blend"
if os.path.normpath(bpy.data.filepath) != os.path.normpath(alvo):
    bpy.ops.wm.save_mainfile(); bpy.ops.wm.open_mainfile(filepath=alvo)
bk = alvo.replace('.blend', '_antes_pesos_2026-10-31.blend')
if not os.path.exists(bk): shutil.copy(alvo, bk); print('backup', bk)
AP.TABELA['Blusa_C1'] = ('Ref_babylook_F_0_roupa', 'cima')     # molde da baby look (lilac crop top do catálogo)
AP.TABELA['Short_C1'] = (AP.CALCA, 'baixo')
AP.rodar(['Blusa_C1', 'Short_C1'])
for t in ('Blusa', 'Short'):
    for i in range(2, 6):
        AP.variante(f'{t}_C1', f'{t}_C{i}'); print('variante', f'{t}_C{i}')
for n in ('Blusa_C1_M', 'Short_C1_M'):
    print('MED', n, AP.medir_dentro(n, 'M'))
bpy.ops.wm.save_mainfile(); print('SALVO', bpy.data.filepath)
