import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, foto, ali_1, ali_6
for m in (camisa, foto, ali_1, ali_6): importlib.reload(m)
bm = ali_6.top(); t = camisa.objeto('A6_Top', bm, 'A6_Top', (0.95, 0.95, 0.95, 1)); bm.free()
ali_1.previa(t, ali_6.regioes_top(), ali_1._lin('#F2F2EF'))
j = bpy.data.objects['A6_Jaqueta']; V = ali_6.VAR6['rosa']; ali_6.atributos_jaqueta(j)
ali_1.previa(j, ali_6.regioes_jaqueta(V), ali_1._lin(V['corpo']), ali_1.franzidos_jaqueta(ali_6.JAQ6))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('a6_p_top34', ['Corpo_F', 'A6_Top'], '34', perto=((0, 0, 1.0), 0.6))
foto.ver('a6_p_topz', ['Corpo_F', 'A6_Top'], '34', perto=((0.05, -0.03, 1.12), 0.20))
C = ['Corpo_F', 'A6_Jaqueta', 'A6_Calca']
foto.ver('a6_p_costas', C, 'costas', perto=((0, 0, 0.70), 2.7))
foto.ver('a6_p_34', C, '34', perto=((0, 0, 0.98), 1.2))
foto.ver('a6_p_frente', C, 'frente', perto=((0, 0, 0.98), 1.2))
foto.ver('a6_p_manga', C, 'cima', perto=((0.25, 0.05, 1.05), 0.45))
