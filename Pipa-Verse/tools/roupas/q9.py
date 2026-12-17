import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto; importlib.reload(foto)
foto.hdri()
for n in range(1, 7):
    for c in bpy.data.collections:
        if c.name.startswith('QSC_'):
            for o in c.objects: o.hide_viewport = o.hide_render = (o.name != f'Camiseta_Q{n}')
    foto.ver(f'q7_Q{n}_costas', ['Corpo_F'] + [f'QSC_{n}'], 'costas', perto=((0, 0, 0.90), 1.45))
for c in bpy.data.collections:
    if c.name.startswith('QSC_'):
        for o in c.objects: o.hide_viewport = o.hide_render = False
foto.ver('q9_vitrine', ['Vitrine_QS'], 'frente', perto=((3.25, 0, 0.85), 7.6))
for c in bpy.data.collections:
    lc = bpy.context.view_layer.layer_collection.children.get(c.name)
    if lc: lc.hide_viewport = c.name not in ('Vitrine_QS', 'Foto')
bpy.ops.wm.save_mainfile()
