import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses as P, ali_pesos as AP
for m in (pesos, P, AP): importlib.reload(m)
src = bpy.data.objects['A11_Moletom']
for perto, longe, zmax, teto in ((0.03, 0.06, 0.82, 0.0), (0.04, 0.08, 0.82, 0.0), (0.03, 0.06, 0.82, 0.4), (0.05, 0.10, 0.84, 0.3)):
    t = src.copy(); t.data = src.data.copy(); t.name = 'A11_teste_pesos'; src.users_collection[0].objects.link(t)
    pesos.misturar_corpo(t, perto=perto, longe=longe, zmax=zmax)
    if teto: pesos.barra_no_colo(t, z_topo=0.80, z_barra=0.66, teto=teto)
    pesos.limpar_pesos(t, suaviza=1)
    print('TESTE', perto, longe, zmax, teto, AP.medir_dentro(t.name, 'F', ('passo', 'agachar', 'bracos_cima', 'torcer')))
    bpy.data.objects.remove(t)
