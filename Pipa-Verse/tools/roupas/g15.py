import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.ver('g15_a', ['Corpo_F', 'Shorts'], 'frente', perto=((0.03, -0.04, 0.645), 0.10))
foto.ver('g15_b', ['Corpo_F', 'Shorts'], 'sola', perto=((0.03, 0.0, 0.645), 0.12))
