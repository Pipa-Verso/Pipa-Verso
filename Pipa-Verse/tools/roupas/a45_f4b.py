import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
bpy.data.objects['A4_Regata_Branca'].hide_viewport = True
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver('a45_f4b_' + v, ['Corpo_F', 'A4_Regata', 'A4_Calca'], v, perto=((0, 0.02, 0.72), 2.1))
foto.ver('a45_f4b_bolso', ['Corpo_F', 'A4_Regata', 'A4_Calca'], '34', perto=((0.17, -0.02, 0.50), 0.35))
foto.ver('a45_f4b_cos', ['Corpo_F', 'A4_Regata', 'A4_Calca'], 'frente', perto=((0.0, -0.05, 0.82), 0.35))
foto.ver('a45_f4b_barra', ['Corpo_F', 'A4_Regata', 'A4_Calca'], '34', perto=((0.08, -0.05, 0.12), 0.45))
