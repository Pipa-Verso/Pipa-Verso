import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1
for m in (camisa, moletom, camiseta, calca, jeans, shorts, foto, ali_1): importlib.reload(m)
bm = ali_1.jaqueta(); j = camisa.objeto('A1_Jaqueta', bm, 'A1_Jaqueta', (0.85, 0.25, 0.45, 1)); bm.free()
bm = ali_1.calca_jogger(); o = camisa.objeto('A1_Calca', bm, 'A1_Calca', (0.85, 0.25, 0.45, 1)); bm.free()
ali_1.atributos_calca(o); ali_1.atributos_jaqueta(j)
V = ali_1.VAR['rosa']
ali_1.previa(o, ali_1.regioes_calca(V), ali_1._lin(V['calca']), ali_1.franzidos_calca())
ali_1.previa(j, ali_1.regioes_jaqueta(V), ali_1._lin(V['corpo']), ali_1.franzidos_jaqueta())
print('jaqueta', len(j.data.polygons), 'calca', len(o.data.polygons))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
C = ['Corpo_F', 'A1_Jaqueta', 'A1_Calca']
foto.ver('a1_p_frente', C, 'frente', perto=((0, 0, 0.72), 2.6))
foto.ver('a1_p_34', C, '34', perto=((0, 0, 0.98), 1.2))
foto.ver('a1_p_barra', C, '34', perto=((0.05, -0.05, 0.80), 0.35))
foto.ver('a1_p_barra_l', C, 'lado', perto=((0.1, 0.02, 0.80), 0.35))
foto.ver('a1_p_punho', C, '34', perto=((0.37, -0.02, 0.95), 0.25))
foto.ver('a1_p_tornozelo', C, '34', perto=((0.0, 0.0, 0.14), 0.40))
foto.ver('a1_p_punho2', C, 'sola', perto=((0.42, 0.07, 0.94), 0.22))
foto.ver('a1_p_axila', C, '34', perto=((0.16, 0.0, 0.99), 0.22))
foto.ver('a1_p_axila2', C, 'frente', perto=((0.16, 0.0, 0.99), 0.22))
import camisa as cm, bmesh
bm = bmesh.new(); bm.from_mesh(j.data)
print('lacos de borda jaqueta', sorted(len(l) for l in cm.lacos_borda(bm)))
print('arestas >2 faces', sum(1 for e in bm.edges if len(e.link_faces) > 2)); bm.free()
