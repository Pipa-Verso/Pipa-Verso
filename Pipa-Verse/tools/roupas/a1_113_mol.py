PARAM = dict(z_topo=0.80, z_barra=0.66, teto=0.6)
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP
for m in (pesos, P, preparar, AP): importlib.reload(m)
# barra do moletom (e a barra xadrez) segue as coxas na frente/lados (a coxa atravessava a barra no agachar/passo)
for n in ('A11_Moletom', 'A11_Moletom_Verde', 'A11_Moletom_Amarelo'):
    for suf, s in (('', 'F'), ('_M', 'M')):
        o = bpy.data.objects[n + suf]
        pesos.barra_no_colo(o, z_topo=PARAM['z_topo'], z_barra=PARAM['z_barra'], teto=PARAM['teto'])
        pesos.limpar_pesos(o, suaviza=1)
        print('DEPOIS', n + suf, AP.medir_dentro(n + suf, s, ('passo', 'agachar')))
bpy.ops.wm.save_mainfile(); print('SALVO')
