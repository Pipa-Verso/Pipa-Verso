TESTES = [(0.80, 0.66, 0.6), (0.82, 0.66, 0.85), (0.85, 0.66, 1.0)]
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, preparar, ali_pesos as AP
for m in (pesos, P, preparar, AP): importlib.reload(m)
src = bpy.data.objects['A11_Moletom']
for zt, zb, teto in TESTES:
    t = src.copy(); t.data = src.data.copy(); t.name = 'A11_teste_pesos'
    src.users_collection[0].objects.link(t)
    pesos.barra_no_colo(t, z_topo=zt, z_barra=zb, teto=teto); pesos.limpar_pesos(t, suaviza=1)
    print('TESTE', zt, zb, teto, AP.medir_dentro(t.name, 'F', ('passo', 'agachar')))
    bpy.data.objects.remove(t)
