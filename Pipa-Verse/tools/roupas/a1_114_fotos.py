import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, poses as P, ali_pesos as AP
for m in (foto, P, AP): importlib.reload(m)
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for n in ('A1_Calca', 'A1_Calca_Azul', 'A6_Calca', 'A11_Moletom'):
    for f in AP.fotos_pose(n, ('passo', 'agachar')): print(f)
