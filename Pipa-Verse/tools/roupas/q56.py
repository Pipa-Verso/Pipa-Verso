import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar as PR
for m in (pesos, poses, PR): importlib.reload(m)
colm = pesos.colecao('Tenis_M')
for n in (5, 6):
    nome = f'Tenis_T{n}'
    PR.preparar(nome, 'Ref_tenis_F_0_roupa', 'pe', colm)
    o = bpy.data.objects[nome]
    print('SL', nome, 'c/ peso', sum(1 for v in o.data.vertices if v.groups), 'de', len(o.data.vertices), PR.medir(nome, 'F', ('passo', 'agachar')))
bpy.ops.wm.save_mainfile()
