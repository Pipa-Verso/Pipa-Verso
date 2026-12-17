import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
for o in list(bpy.data.collections['Corpo_F'].objects) + list(bpy.data.collections['Corpo_M'].objects):
    if o.get('papel') == 'roupa': o.hide_viewport = True
foto.ver('a8_lado_a_lado', ['Corpo_F', 'Gari', 'Corpo_M', 'Policial'], 'frente')
foto.ver('a8_lado_a_lado34', ['Corpo_F', 'Gari', 'Corpo_M', 'Policial'], '34')
foto.ver('a8_gari', ['Corpo_F', 'Gari'], 'frente', perto=((0, -0.05, 0.85), 1.25))
foto.ver('a8_policial', ['Corpo_M', 'Policial'], 'frente', perto=((1.2, -0.05, 0.85), 1.25))
foto.ver('a8_gari_costas', ['Corpo_F', 'Gari'], 'costas', perto=((0, 0.05, 0.85), 1.25))
foto.ver('a8_policial_lado', ['Corpo_M', 'Policial'], 'lado', perto=((1.2, 0.0, 0.85), 1.25))
