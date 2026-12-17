import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import ali_pesos as AP; importlib.reload(AP)
G = [('A1_Jaqueta', ['A1_Jaqueta_Roxo', 'A1_Jaqueta_Azul']), ('A1_Calca', ['A1_Calca_Roxo', 'A1_Calca_Azul']),
     ('A4_Regata_Preta', ['A4_Regata_Branca']), ('A4_Calca_Pink', ['A4_Calca_Azul']), ('A4_Luvas_Pretas', ['A4_Luvas_Brancas']),
     ('A6_Jaqueta', ['A6_Jaqueta_Verde', 'A6_Jaqueta_Azul', 'A6_Jaqueta_Lilas']), ('A6_Calca', ['A6_Calca_Lilas', 'A6_Calca_Verde', 'A6_Calca_Azul']),
     ('A7_Calca_Vermelha', ['A7_Calca_Preta', 'A7_Calca_Cinza']), ('A11_Moletom', ['A11_Moletom_Verde', 'A11_Moletom_Amarelo']),
     ('A11_Calca', ['A11_Calca_Verde', 'A11_Calca_Amarelo'])]
for b, vs in G:
    print(b, [(v, AP.mesma_malha(bpy.data.objects[b], bpy.data.objects[v])) for v in vs])
