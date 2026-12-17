import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP, foto
for m in (pesos, P, preparar, AP, foto): importlib.reload(m)
print('Esq_M em', tuple(round(c, 3) for c in bpy.data.objects['Esq_M'].matrix_world.to_translation()))
for n in ('A14_Short_azul', 'A14_Short_preto'):
    o = bpy.data.objects[n]
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = None; o.matrix_world.identity()
    print('RASGO', n, AP.separar_pernas_costuradas(o, zmax=0.606))
AP.rodar(['A14_Short_azul', 'A14_Short_preto'])
foto.hdri()
AP.fotos_pose('A14_Short_azul', ('passo',), tipo='baixo'); AP.fotos_pose('A14_Short_preto', ('passo',), tipo='baixo')
esq = bpy.data.objects['Esq_M']
for n, ps in (('A9_Calca_azul_M', 'passo'), ('A1_Jaqueta_M', 'bracos_cima'), ('A15_Short_lacos_M', 'passo')):
    o = bpy.data.objects[n]; col = o.users_collection[0]
    for x in col.objects: x.hide_viewport = (x != o)
    P.aplicar(esq, ps)
    foto.ver(f'aj_P_{n}_{ps}_34', ['Corpo_M', col.name], '34')
    P.zerar(esq)
    for x in col.objects: x.hide_viewport = False
print('M', AP.medir_dentro('A9_Calca_azul_M', 'M', ('passo', 'agachar')), AP.medir_dentro('A1_Jaqueta_M', 'M', ('bracos_cima',)))
bpy.ops.wm.save_mainfile(); print('SALVO')
