import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
C = ['Corpo_F', 'A1_Jaqueta', 'A1_Calca']
foto.ver('a1_p_punho', C, '34', perto=((0.42, 0.07, 0.94), 0.22))
foto.ver('a1_p_punho2', C, 'sola', perto=((0.42, 0.07, 0.94), 0.22))
foto.ver('a1_p_axila', C, '34', perto=((0.16, 0.0, 0.99), 0.22))
foto.ver('a1_p_axila2', C, 'frente', perto=((0.16, 0.0, 0.99), 0.22))
