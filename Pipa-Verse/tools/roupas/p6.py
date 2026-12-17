import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
G = ['Corpo_M', 'Policial']; X = 1.2
foto.ver('p6_etiqueta', G, 'frente', perto=((X + 0.09, -0.08, 0.99), 0.14))
foto.ver('p6_bone', G, 'frente', perto=((X, -0.05, 1.46), 0.22))
foto.ver('p6_peito', G, 'frente', perto=((X, -0.05, 0.95), 0.60))
foto.ver('p6_inteiro34', G, '34')
