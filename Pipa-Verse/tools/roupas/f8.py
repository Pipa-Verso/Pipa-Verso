import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
o = bpy.data.objects['Camisa_gari']
for nome, vis, c, d in (('f8_manga_frente', 'frente', (0.24, 0.0, 1.02), 0.30), ('f8_manga_costas', 'costas', (0.24, 0.07, 1.02), 0.30),
                         ('f8_manga_lado', 'lado', (0.24, 0.05, 1.02), 0.30), ('f8_axila', '34', (0.20, 0.03, 0.98), 0.25)):
    foto.ver(nome, ['Corpo_F', 'Gari'], vis, perto=(c, d))
w = o.modifiers.new('fio', 'WIREFRAME'); w.thickness = 0.0005; w.use_replace = False
foto.ver('f8_manga_fio', ['Corpo_F', 'Gari'], 'frente', perto=((0.24, 0.0, 1.02), 0.30))
o.modifiers.remove(w)
