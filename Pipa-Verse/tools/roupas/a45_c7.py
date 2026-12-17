# item 7: calça cargo paraquedas — geometria (da calça cargo do conjunto 4) + fotos de conferência antes de assar
import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, shorts, bermuda, detalhes, foto, ali_45 as A
for m in (camisa, calca, jeans, shorts, bermuda, detalhes, foto, A): importlib.reload(m)
o = bpy.data.objects.get('A7_teste')
if o: bpy.data.objects.remove(o, do_unlink=True)
camisa.objeto('A7_teste', A.cargo_montar(A.CARGO7), 'A7_Calca', (0.60, 0.06, 0.10, 1))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver('a45_c7_' + v, ['Corpo_F', 'A7_Calca'], v, perto=((0, 0.02, 0.48), 2.3))
foto.ver('a45_c7_barra', ['Corpo_F', 'A7_Calca'], '34', perto=((0.10, -0.03, 0.10), 0.40))
foto.ver('a45_c7_cos', ['Corpo_F', 'A7_Calca'], 'frente', perto=((0.0, -0.05, 0.76), 0.35))
