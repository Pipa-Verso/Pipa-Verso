import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
col = bpy.data.collections['QS']
for o in col.objects: o.hide_viewport = o.hide_render = (o.name != 'Polo_base')
foto.ver('q6_polo_gola34', ['Corpo_F', 'QS'], '34', perto=((0.0, -0.01, 1.16), 0.16))
foto.ver('q6_polo_gola_lado', ['Corpo_F', 'QS'], 'lado', perto=((0.0, 0.02, 1.16), 0.16))
foto.ver('q6_polo_costas', ['Corpo_F', 'QS'], 'costas', perto=((0.0, 0.03, 1.15), 0.20))
