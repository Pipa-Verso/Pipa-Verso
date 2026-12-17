import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1
for m in (camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1): importlib.reload(m)
bm = ali_1.jaqueta(); j = camisa.objeto('A1_Jaqueta', bm, 'A1_Jaqueta', (0.85, 0.25, 0.45, 1)); bm.free()
bm = ali_1.calca_jogger(); o = camisa.objeto('A1_Calca', bm, 'A1_Calca', (0.85, 0.25, 0.45, 1)); bm.free()
V = ali_1.VAR['rosa']
ali_1.atributos_calca(o); ali_1.previa(o, ali_1.regioes_calca(V), ali_1._lin(V['calca']))
ali_1.atributos_jaqueta(j); ali_1.previa(j, ali_1.regioes_jaqueta(V), ali_1._lin(V['corpo']))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
for v in ('frente', '34', 'lado', 'costas'):
    foto.ver('a1_c3_' + v, ['Corpo_F', 'A1_Jaqueta', 'A1_Calca'], v, perto=((0, 0, 0.72), 2.6))
