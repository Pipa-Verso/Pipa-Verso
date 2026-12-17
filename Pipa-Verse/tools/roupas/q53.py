import bpy, sys, importlib, os; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar as PR
for m in (pesos, poses, PR): importlib.reload(m)
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Camisetas_Jotaz.blend"
if os.path.normpath(bpy.data.filepath) != os.path.normpath(alvo):
    bpy.ops.wm.save_mainfile(); bpy.ops.wm.open_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
import shutil; shutil.copy(alvo, alvo.replace('.blend', '_antes_pesos_2026-10-30.blend'))
colm = pesos.colecao('Jotaz_M')
for n in (1, 5, 6, 7, 8, 9):
    nome = f'Camiseta_J{n}'
    a, d = PR.preparar(nome, 'Ref_camisa_social_F_0_roupa', 'cima', colm)
    print('PREP', nome, 'tri', a, '->', d)
for n in (1, 7):
    print('MED', f'Camiseta_J{n}', PR.medir(f'Camiseta_J{n}', 'F'))
    print('MED', f'Camiseta_J{n}_M', PR.medir(f'Camiseta_J{n}_M', 'M'))
bpy.ops.wm.save_mainfile()
