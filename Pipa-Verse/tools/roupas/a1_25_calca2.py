import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1
for m in (camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1): importlib.reload(m)
bm = ali_1.calca_jogger(); o = camisa.objeto('A1_Calca', bm, 'A1_Calca', (0.85, 0.25, 0.45, 1)); bm.free()
ali_1.atributos_calca(o)
V = ali_1.VAR['rosa']; j = bpy.data.objects['A1_Jaqueta']
ali_1.previa(o, ali_1.regioes_calca(V), ali_1._lin(V['calca']), ali_1.franzidos_calca())
ali_1.previa(j, ali_1.regioes_jaqueta(V), ali_1._lin(V['corpo']), ali_1.franzidos_jaqueta())
C = ['Corpo_F', 'A1_Jaqueta', 'A1_Calca']
foto.ver('a1_p_frente', C, 'frente', perto=((0, 0, 0.72), 2.6))
foto.ver('a1_p_34', C, '34', perto=((0, 0, 0.98), 1.2))
foto.ver('a1_p_barra', C, '34', perto=((0.05, -0.05, 0.80), 0.35))
foto.ver('a1_p_tornozelo', C, '34', perto=((0.0, 0.0, 0.14), 0.40))
foto.ver('a1_p_pernas', C, '34', perto=((0.0, 0.0, 0.42), 1.3))
