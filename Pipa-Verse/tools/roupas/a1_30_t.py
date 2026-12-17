import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto, ali_1; importlib.reload(ali_1)
j = bpy.data.objects['A1_Jaqueta']; V = ali_1.VAR['rosa']
ali_1.previa(j, ali_1.regioes_jaqueta(V), ali_1._lin(V['corpo']), ali_1.franzidos_jaqueta())
foto.ver('a1_t_com', ['A1_Jaqueta'], 'sola', perto=((0.40, 0.07, 0.93), 0.12))
foto.ver('a1_t_barra', ['A1_Jaqueta','A1_Calca','Corpo_F'], '34', perto=((0.05, -0.05, 0.80), 0.35))

ali_1.previa(j, ali_1.regioes_jaqueta(V), ali_1._lin(V['corpo']), ali_1.franzidos_jaqueta())
