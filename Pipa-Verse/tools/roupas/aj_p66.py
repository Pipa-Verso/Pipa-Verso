import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP
for m in (pesos, P, preparar, AP): importlib.reload(m)
AP.AXILA['teto'] = 0.0; AP.AXILA['voltas'] = 0
for n in ('A1_Jaqueta', 'A4_Regata_Preta'):
    o = bpy.data.objects[n]
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = None; o.matrix_world.identity()
    base = o.data.copy()
    for mm in (0.004, 0.007):
        o.data = base.copy(); o.data.name = n
        print('folga', n, mm, AP.folga_ombro(o, mm))
        AP.processar(n)
        print('TESTE', n, mm, AP.medir_dentro(n, 'F', ('bracos_cima', 'bracos_frente', 'torcer')))
        for mdf in list(o.modifiers): o.modifiers.remove(mdf)
        o.parent = None; o.matrix_world.identity()
    o.data = base.copy(); o.data.name = n; AP.processar(n)       # volta sem folga (decisão depois)
