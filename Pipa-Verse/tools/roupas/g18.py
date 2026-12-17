import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for vista in ('frente', '34', 'lado', 'costas', '34c'):
    foto.ver('g18_' + vista, ['Corpo_F', 'Shorts', 'Blusas'], vista, perto=((0, 0, 0.92), 1.25))
foto.ver('g18_gola', ['Corpo_F', 'Shorts', 'Blusas'], 'frente', perto=((0, -0.05, 1.08), 0.35))
foto.ver('g18_short', ['Corpo_F', 'Shorts', 'Blusas'], '34', perto=((0, 0, 0.72), 0.55))
