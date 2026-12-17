import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import pesos, poses, preparar, ali_pesos as AP, foto
for m in (pesos, poses, preparar, AP, foto): importlib.reload(m)
for n in ():
    o = bpy.data.objects[n]
    for m in [m for m in o.modifiers if m.type == 'ARMATURE']: o.modifiers.remove(m)
    print('PONTE', n, AP.separar_ponte(o))
AP.rodar(['A1_Calca', 'A11_Calca'])
foto.hdri()
AP.fotos_pose('A1_Calca', ('passo',), tipo='baixo')
bpy.data.objects['A1_Calca'].hide_viewport = False
foto.ver('aj_P_A1_Calca_entrepernas', ['Corpo_F', 'A1_Calca'], 'frente', perto=((0.0, -0.05, 0.40), 0.30))
