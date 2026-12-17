import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('a45_corpo_frente', ['Corpo_F'], 'frente', perto=((0, 0, 0.80), 1.9))
foto.ver('a45_corpo_lado', ['Corpo_F'], 'lado', perto=((0, 0, 0.80), 1.9))
