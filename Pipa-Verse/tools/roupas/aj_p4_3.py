import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
GRUPOS = "A7_Calca_Vermelha:A7_Calca_Preta,A7_Calca_Cinza|A11_Calca:A11_Calca_Verde,A11_Calca_Amarelo"
for g in GRUPOS.split('|'):
    base, vs = g.split(':')
    if base in ('A1_Calca', 'A6_Calca'):           # pernas costuradas na geração: volta a malha aprovada (ver relatório)
        o = bpy.data.objects[base]
        for m in list(o.modifiers): o.modifiers.remove(m)
        o.parent = None; o.matrix_world.identity(); AP.restaurar_malha(base)
    AP.rodar([base])
    for v in [x for x in vs.split(',') if x]:
        AP.variante(base, v); print('VARIANTE', v, '<-', base)
bpy.ops.wm.save_mainfile(); print('SALVO')
