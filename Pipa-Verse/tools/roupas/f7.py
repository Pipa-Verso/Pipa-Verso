import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
c = bpy.data.objects['Camisa_gari']; c.hide_viewport = True
foto.ver('f7_virilha', ['Corpo_F', 'Gari'], 'frente', perto=((0.0, -0.05, 0.66), 0.30))
foto.ver('f7_virilha34', ['Corpo_F', 'Gari'], '34', perto=((0.0, -0.05, 0.66), 0.30))
c.hide_viewport = False
