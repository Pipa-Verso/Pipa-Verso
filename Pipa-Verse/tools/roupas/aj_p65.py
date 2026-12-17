import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP
for m in (pesos, P, preparar, AP): importlib.reload(m)
o = bpy.data.objects['A1_Jaqueta']
AP.AXILA['teto'] = 0.0; AP.AXILA['voltas'] = 0
AP.processar('A1_Jaqueta')
import copy
def salvar_pesos():
    return [[(g.group, g.weight) for g in v.groups] for v in o.data.vertices]
def voltar(W):
    for g in o.vertex_groups: g.remove(range(len(o.data.vertices)))
    for i, l in enumerate(W):
        for gi, w in l: o.vertex_groups[gi].add([i], w, 'REPLACE')
W0 = salvar_pesos()
print('BASE', AP.medir_dentro('A1_Jaqueta', 'F', ('bracos_cima', 'bracos_frente', 'torcer')))
for teto in (0.4, 0.8):
    voltar(W0)
    AP.ombro_no_ombro(o, teto)
    print('OMBRO', teto, AP.medir_dentro('A1_Jaqueta', 'F', ('bracos_cima', 'bracos_frente', 'torcer')))
