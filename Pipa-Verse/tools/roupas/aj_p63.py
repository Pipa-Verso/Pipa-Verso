import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP
for m in (pesos, P, preparar, AP): importlib.reload(m)
o = bpy.data.objects['A1_Jaqueta']
for m in list(o.modifiers): o.modifiers.remove(m)
o.parent = None; o.matrix_world.identity()
base = o.data.copy()
for teto in (0.3, 0.45):
    for mm in (0.0, 0.003):
        o.data = base.copy(); o.data.name = 'A1_Jaqueta'
        if mm: AP.folga_ombro(o, mm)
        AP.AXILA['teto'] = teto
        a, d = AP.processar('A1_Jaqueta')
        print('TESTE teto', teto, 'folga', mm, AP.medir_dentro('A1_Jaqueta', 'F', ('bracos_cima', 'bracos_frente', 'torcer')))
        for mdf in list(o.modifiers): o.modifiers.remove(mdf)
        o.parent = None; o.matrix_world.identity()
