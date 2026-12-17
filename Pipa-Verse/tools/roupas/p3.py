import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
G = ['Corpo_M', 'Policial']; X = 1.2; o = bpy.data.objects['Camisa_policial']
w = o.modifiers.new('fio', 'WIREFRAME'); w.thickness = 0.0003; w.use_replace = False
foto.ver('p3_etiqueta_fio', G, 'frente', perto=((X + 0.09, -0.08, 0.99), 0.16))
o.modifiers.remove(w)
foto.ver('p3_ombro', G, '34', perto=((X + 0.14, 0.0, 1.08), 0.30))
foto.ver('p3_ombro_cima', G, '34', perto=((X + 0.12, 0.03, 1.12), 0.30))
