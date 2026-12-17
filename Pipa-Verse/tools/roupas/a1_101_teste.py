import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, jeans, shorts, bermuda, foto, ali_1
for m in (camisa, calca, jeans, shorts, bermuda, foto, ali_1): importlib.reload(m)
bm = ali_1.calca_jogger(); o = camisa.objeto('A1_Calca_novo', bm, 'A1_Teste', (0.85, 0.25, 0.45, 1)); bm.free()
ali_1.atributos_calca(o); V = ali_1.VAR['rosa']
ali_1.previa(o, ali_1.regioes_calca(V), ali_1._lin(V['calca']), ali_1.franzidos_calca())
import numpy as np
P = np.array([v.co[:] for v in o.data.vertices]); pe = P[P[:, 2] < 0.62]
print('perna: |x| mínimo abaixo de 0.62 =', round(float(np.abs(pe[:, 0]).min()) * 1000, 1), 'mm')
# faces atravessando o meio abaixo da virilha
cruz = sum(1 for f in o.data.polygons if max(o.data.vertices[i].co.z for i in f.vertices) < 0.62 and
           min(o.data.vertices[i].co.x for i in f.vertices) < 0 < max(o.data.vertices[i].co.x for i in f.vertices))
print('faces cruzando o meio abaixo de 0.62:', cruz, 'faces', len(o.data.polygons))
for x in bpy.data.collections['Corpo_F'].objects: x.hide_viewport = x.hide_render = x.get('papel') == 'roupa'
foto.ver('a1_n_frente', ['Corpo_F', 'A1_Teste'], 'frente', perto=((0, 0, 0.45), 1.3))
foto.ver('a1_n_entre', ['A1_Teste'], 'frente', perto=((0, -0.05, 0.45), 0.35))
foto.ver('a1_n_baixo', ['A1_Teste'], 'sola', perto=((0, 0.0, 0.62), 0.35))
