import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
G = ['Corpo_M', 'Policial']; X = 1.2; o = bpy.data.objects['Camisa_policial']
w = o.modifiers.new('fio', 'WIREFRAME'); w.thickness = 0.0003; w.use_replace = False
foto.ver('p5_lado_axila', G, 'lado', perto=((X + 0.15, 0.0, 0.97), 0.14))
foto.ver('p5_punho_fio', G, 'frente', perto=((X + 0.27, 0.0, 0.99), 0.10))
o.modifiers.remove(w)
foto.ver('p5_lado_axila_s', G, 'lado', perto=((X + 0.15, 0.0, 0.97), 0.14))
