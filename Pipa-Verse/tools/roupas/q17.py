import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, moletom, detalhes, foto
for m in (camisa, camiseta, detalhes, moletom, foto): importlib.reload(m)
sc = bpy.context.scene
tmp = bpy.data.collections.get('Moletons_teste') or bpy.data.collections.new('Moletons_teste')
if tmp.name not in sc.collection.children: sc.collection.children.link(tmp)
for o in list(tmp.objects): bpy.data.objects.remove(o)
PECAS = [('T_M6', lambda: moletom.montar_capuz(moletom.CAPUZ, False, 'inteiro', com_cordao=False), (0.65, 0.07, 0.08, 1)),
         ('T_M5', lambda: moletom.montar_capuz(moletom.CAPUZ, True, 'dividido'), (0.06, 0.08, 0.18, 1))]
for nome, fn, cor in PECAS:
    o = camisa.objeto(nome, fn(), 'Moletons_teste', cor)
    print('CAP', nome, len(o.data.vertices), 'vert', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
for nome, *_ in PECAS:
    for o in tmp.objects: o.hide_viewport = o.hide_render = (o.name != nome)
    G = ['Corpo_F', 'Moletons_teste']
    foto.ver(f'q17_{nome}_frente', G, 'frente', perto=((0, 0, 0.92), 1.5))
    foto.ver(f'q17_{nome}_34', G, '34', perto=((0, 0.0, 1.10), 0.55))
    foto.ver(f'q17_{nome}_costas', G, 'costas', perto=((0, 0.03, 1.05), 0.70))
    foto.ver(f'q17_{nome}_lado', G, 'lado', perto=((0, 0.03, 1.08), 0.55))
    foto.ver(f'q17_{nome}_barra', G, 'frente', perto=((0, 0, 0.72), 0.55))
