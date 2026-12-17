import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP
for m in (pesos, poses, preparar, AP): importlib.reload(m)
GRUPOS = "A4_Regata_Preta:A4_Regata_Branca|A4_Calca_Pink:A4_Calca_Azul"
for g in GRUPOS.split('|'):
    base, vs = g.split(':')
    if base != 'A9_Calca_azul': AP.rodar([base])
    for v in [x for x in vs.split(',') if x]:
        AP.variante(base, v); print('VARIANTE', v, '<-', base)
bpy.ops.wm.save_mainfile(); print('SALVO')
