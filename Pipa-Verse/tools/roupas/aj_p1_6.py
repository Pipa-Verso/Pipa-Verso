import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
GRUPOS = "A6_Jaqueta:A6_Jaqueta_Verde,A6_Jaqueta_Azul,A6_Jaqueta_Lilas|A6_Calca:A6_Calca_Lilas,A6_Calca_Verde,A6_Calca_Azul"
for g in GRUPOS.split('|'):
    base, vs = g.split(':')
    if base != 'A9_Calca_azul': AP.rodar([base])
    for v in [x for x in vs.split(',') if x]:
        AP.variante(base, v); print('VARIANTE', v, '<-', base)
bpy.ops.wm.save_mainfile(); print('SALVO')
