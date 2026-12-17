# calça do gari: base + bainhas + cós com passantes + faixas refletivas na canela
import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, detalhes as dt, foto
for m in (camisa, calca, dt, foto): importlib.reload(m)
from mathutils import Vector
P = calca.GARI
bm = calca.base(P)
lay = bm.faces.layers.int.new('peca')
for l in camisa.lacos_borda(bm):
    z = sum(v.co.z for v in l) / len(l)
    if z < 0.5: camisa.barra_horizontal(bm, l, esp=0.0032, fundo=0.025)
    else: camisa.bainha(bm, l, comp=0.010)
alvo = dt.bvh(bm)
# cós (3,5 cm) por cima da calça, ainda por baixo da LB1
dt.faixa_corte(bm, (0, 0, 0), (0, 0, 1), P['z_cos'] - 0.036, P['z_cos'] + 0.001, eleva=0.0015, tag=3)
alvo = dt.bvh(bm)
# passantes: 6 (2 na frente, 2 nos lados, 2 atrás)
for a in (-62, -118, -10, -170, 55, 125):
    dt.passante(bm, alvo, a, P['z_cos'] - 0.040, P['z_cos'] + 0.002)
# faixa refletiva na canela (5 cm), nas duas pernas, feita do próprio tecido
for lado in (1, -1):
    dt.faixa_refletiva(bm, (0, 0, 0), (0, 0, 1), 0.210, 0.275, filtro=lambda co, lado=lado: co.x * lado > -0.001)
o = camisa.objeto('Calca_gari', bm, 'Gari', (0.85, 0.22, 0.04, 1))
cores = {0: (0.85, 0.22, 0.04, 1), 1: (0.8, 0.2, 0.04, 1), 2: (0.75, 0.95, 0.10, 1), 3: (0.78, 0.2, 0.04, 1), 4: (0.7, 0.18, 0.03, 1), 10: (0.85, 0.22, 0.04, 1), 12: (0.62, 0.64, 0.66, 1)}
o.data.materials.clear(); ordem = sorted(cores)
for k in ordem:
    m = bpy.data.materials.get(f'ver_gari_{k}') or bpy.data.materials.new(f'ver_gari_{k}'); m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = cores[k]; m.use_backface_culling = False
    o.data.materials.append(m)
la = o.data.attributes.get('peca')
for p in o.data.polygons: p.material_index = ordem.index(la.data[p.index].value) if la.data[p.index].value in ordem else 0
print('calça', len(o.data.vertices), 'vért', sum(len(p.vertices)-2 for p in o.data.polygons), 'tri')
c = bpy.data.objects['Camisa_gari']; c.hide_viewport = True
foto.ver('a5_calca', ['Corpo_F', 'Gari'], 'frente')
foto.ver('a5_calca34', ['Corpo_F', 'Gari'], '34')
c.hide_viewport = False
foto.ver('a5_tudo', ['Corpo_F', 'Gari'], 'frente')
foto.ver('a5_tudo34', ['Corpo_F', 'Gari'], '34')
