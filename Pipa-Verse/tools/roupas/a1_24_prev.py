import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1
for m in (camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1): importlib.reload(m)
V = ali_1.VAR[VAR_NOME] if 'VAR_NOME' in globals() else ali_1.VAR['rosa']
o = bpy.data.objects['A1_Calca']; j = bpy.data.objects['A1_Jaqueta']
ali_1.previa(o, ali_1.regioes_calca(V), ali_1._lin(V['calca']), ali_1.franzidos_calca())
ali_1.previa(j, ali_1.regioes_jaqueta(V), ali_1._lin(V['corpo']), ali_1.franzidos_jaqueta())
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
C = ['Corpo_F', 'A1_Jaqueta', 'A1_Calca']
foto.ver('a1_p_frente', C, 'frente', perto=((0, 0, 0.72), 2.6))
foto.ver('a1_p_34', C, '34', perto=((0, 0, 0.98), 1.2))
foto.ver('a1_p_barra', C, '34', perto=((0.05, -0.05, 0.80), 0.35))
foto.ver('a1_p_punho', C, 'frente', perto=((0.37, -0.02, 0.95), 0.25))
foto.ver('a1_p_tornozelo', C, '34', perto=((0.0, 0.0, 0.14), 0.40))
