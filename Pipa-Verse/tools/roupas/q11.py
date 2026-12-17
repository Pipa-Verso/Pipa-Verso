import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, moletom, detalhes, foto
for m in (camisa, camiseta, detalhes, moletom, foto): importlib.reload(m)
col = bpy.data.collections.get('Moletons') or bpy.data.collections.new('Moletons')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
PECAS = [('Moletom_M4_base', moletom.CARECA, False, (0.55, 0.55, 0.56, 1)), ('Moletom_M2_base', moletom.GOLA_ALTA, False, (0.06, 0.06, 0.07, 1)),
         ('Moletom_M1_base', moletom.MEIO_ZIPER, True, (0.06, 0.06, 0.07, 1))]
for nome, P, z, cor in PECAS:
    old = bpy.data.objects.get(nome)
    if old: bpy.data.objects.remove(old)
    o = camisa.objeto(nome, moletom.montar(P, z), 'Moletons', cor)
    print('MOL', nome, len(o.data.vertices), 'vért', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
for nome, *_ in PECAS:
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != nome)
    foto.ver(f'q11_{nome}_frente', ['Corpo_F', 'Moletons'], 'frente', perto=((0, 0, 0.92), 1.5))
    foto.ver(f'q11_{nome}_34', ['Corpo_F', 'Moletons'], '34', perto=((0, 0, 0.95), 1.0))
    foto.ver(f'q11_{nome}_gola', ['Corpo_F', 'Moletons'], '34', perto=((0, -0.02, 1.15), 0.28))
    foto.ver(f'q11_{nome}_punho', ['Corpo_F', 'Moletons'], 'frente', perto=((0.40, 0.0, 0.93), 0.30))
bpy.ops.wm.save_mainfile()
for o in col.objects: o.hide_viewport = o.hide_render = (o.name != 'Moletom_M1_base')
foto.ver('q11_M1_ziper', ['Corpo_F', 'Moletons'], 'frente', perto=((0, -0.05, 1.07), 0.30))
