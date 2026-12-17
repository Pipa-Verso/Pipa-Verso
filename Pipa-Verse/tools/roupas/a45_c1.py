import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, shorts, bermuda, detalhes, foto, ali_45 as A
for m in (camisa, calca, jeans, shorts, bermuda, detalhes, foto, A): importlib.reload(m)
bm = A.cargo_montar()
camisa.objeto('A4_teste_calca', bm, 'A4_Calca', (0.80, 0.08, 0.40, 1))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver('a45_c1_' + v, ['Corpo_F', 'A4_Calca'], v, perto=((0, 0.02, 0.48), 2.3))
foto.ver('a45_c1_z1', ['Corpo_F', 'A4_Calca'], '34', perto=((0.15, -0.02, 0.50), 0.40))
