import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
G = ['Corpo_M', 'Policial']; X = 1.2
foto.ver('p4_axila_costas', G, 'costas', perto=((X + 0.16, 0.05, 0.98), 0.18))
foto.ver('p4_canto_bolso', G, 'frente', perto=((X + 0.115, -0.08, 0.97), 0.10))
foto.ver('p4_punho', G, 'frente', perto=((X + 0.27, 0.0, 0.99), 0.12))
