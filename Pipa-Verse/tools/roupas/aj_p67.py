import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP, foto
for m in (pesos, P, preparar, AP, foto): importlib.reload(m)
foto.hdri()
esq = bpy.data.objects['Esq_F']
def fotos(n, ps, rot, s='F'):
    o = bpy.data.objects[n]; col = o.users_collection[0]
    for x in col.objects: x.hide_viewport = (x != o)
    e = bpy.data.objects['Esq_' + s]; P.aplicar(e, ps)
    for v in ('frente', '34', 'lado'):
        foto.ver(f'aj_P2_{n}_{ps}_{rot}_{v}', ['Corpo_' + s, col.name], v)
    P.zerar(e)
    for x in col.objects: x.hide_viewport = False
print('ANTES cinto', AP.medir_dentro('A5_Cinto', 'F', ('passo', 'agachar', 'torcer')))
fotos('A5_Cinto', 'agachar', 'antes')
AP.rodar(['A5_Cinto'], ('bracos_cima', 'bracos_frente', 'passo', 'agachar', 'torcer'))
print('DEPOIS cinto M', AP.medir_dentro('A5_Cinto_M', 'M', ('passo', 'agachar')))
fotos('A5_Cinto', 'agachar', 'depois'); fotos('A5_Cinto', 'passo', 'depois'); fotos('A5_Cinto_M', 'agachar', 'depois', 'M')
for v in ('A1_Jaqueta_Roxo', 'A1_Jaqueta_Azul'): AP.variante('A1_Jaqueta', v)
AP.variante('A4_Regata_Preta', 'A4_Regata_Branca')
for n in ('A1_Jaqueta', 'A6_Jaqueta', 'A4_Regata_Preta', 'A11_Moletom'):
    print('AXILA', n, AP.medir_dentro(n, 'F', ('bracos_cima', 'bracos_frente')), 'M', AP.medir_dentro(n + '_M', 'M', ('bracos_cima',)))
    fotos(n, 'bracos_cima', 'final')
bpy.ops.wm.save_mainfile(); print('SALVO')
