import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, moletom, detalhes, foto
for m in (camisa, camiseta, detalhes, moletom, foto): importlib.reload(m)
col = bpy.data.collections['Moletons']
PECAS = [('Moletom_M6_base', lambda: moletom.montar_capuz(moletom.CAPUZ, False, 'inteiro'), (0.6, 0.05, 0.06, 1)),
         ('Moletom_M5_base', lambda: moletom.montar_capuz(moletom.CAPUZ, True, 'dividido'), (0.04, 0.06, 0.15, 1)),
         ('Moletom_M3_base', lambda: moletom.montar_bomber(), (0.78, 0.79, 0.80, 1))]
for nome, fn, cor in PECAS:
    old = bpy.data.objects.get(nome)
    if old: bpy.data.objects.remove(old)
    o = camisa.objeto(nome, fn(), 'Moletons', cor)
    print('MOL', nome, len(o.data.vertices), 'vert', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
for nome, *_ in PECAS:
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != nome)
    foto.ver(f'q13_{nome}_frente', ['Corpo_F', 'Moletons'], 'frente', perto=((0, 0, 0.95), 1.4))
    foto.ver(f'q13_{nome}_34', ['Corpo_F', 'Moletons'], '34', perto=((0, 0, 0.98), 0.95))
    foto.ver(f'q13_{nome}_gola', ['Corpo_F', 'Moletons'], '34', perto=((0, 0.0, 1.17), 0.35))
    foto.ver(f'q13_{nome}_costas', ['Corpo_F', 'Moletons'], 'costas', perto=((0, 0, 1.0), 1.1))
bpy.ops.wm.save_mainfile()
