import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
G = ['Corpo_M', 'Policial']; X = 1.2
foto.ver('p2_bone_frente', G, 'frente', perto=((X, -0.05, 1.45), 0.30))
foto.ver('p2_peito', G, 'frente', perto=((X, -0.05, 0.98), 0.50))
foto.ver('p2_manga', G, '34', perto=((X + 0.26, 0.0, 1.0), 0.25))
