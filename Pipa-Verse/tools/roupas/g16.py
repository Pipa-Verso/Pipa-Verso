import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
for vista in ('frente', '34', 'lado', 'costas'):
    foto.ver('g16_' + vista, ['Corpo_F', 'Shorts', 'Blusas'], vista, perto=((0, 0, 0.90), 1.25))
foto.ver('g16_cintura', ['Corpo_F', 'Shorts', 'Blusas'], '34', perto=((0.05, -0.05, 0.81), 0.25))
