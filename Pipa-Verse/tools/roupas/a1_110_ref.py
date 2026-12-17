import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import poses as P, ali_pesos as AP
for m in (P, AP): importlib.reload(m)
for n in ('A11_Moletom', 'A1_Jaqueta', 'A6_Jaqueta', 'A4_Regata_Branca'):
    if bpy.data.objects.get(n): print('REF', n, AP.medir_dentro(n, 'F', ('agachar', 'bracos_cima')))
