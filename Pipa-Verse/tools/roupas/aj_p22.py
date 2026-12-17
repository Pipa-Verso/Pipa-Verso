import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP, foto, poses; importlib.reload(AP); importlib.reload(foto)
for n in ('A5_Polainas', 'A4_Luvas_Pretas', 'A4_Regata_Preta', 'A1_Calca', 'A14_Short_azul', 'A9_Calca_azul'):
    print('DENTRO', n, AP.medir_dentro(n))
foto.hdri()
AP.fotos_pose('A1_Calca', ('passo',), tipo='baixo')
AP.fotos_pose('A14_Short_azul', ('agachar',), tipo='baixo')
