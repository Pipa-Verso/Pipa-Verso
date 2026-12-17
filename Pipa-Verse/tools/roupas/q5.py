import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, foto; importlib.reload(camisa); importlib.reload(camiseta); importlib.reload(foto)
import os
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Camisetas_QuebradaStore.blend"
if os.path.basename(bpy.data.filepath) != 'Camisetas_QuebradaStore.blend':
    bpy.ops.wm.save_mainfile()
    for cn in ('Vitrine_Jotaz', 'Jotaz') + tuple(f'JZ_{n}' for n in range(1, 10)):
        c = bpy.data.collections.get(cn)
        if c:
            for o in list(c.objects): bpy.data.objects.remove(o)
            bpy.data.collections.remove(c)
    bpy.ops.wm.save_as_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
col = bpy.data.collections.get('QS') or bpy.data.collections.new('QS')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
for nome, fn, cor in (('Camiseta_basica_base', camiseta.montar_basica, (0.85, 0.85, 0.82, 1)), ('Polo_base', camiseta.montar_polo, (0.9, 0.9, 0.86, 1))):
    old = bpy.data.objects.get(nome)
    if old: bpy.data.objects.remove(old)
    o = camisa.objeto(nome, fn(), 'QS', cor)
    print('QS', nome, len(o.data.vertices), 'vért', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
G = ['Corpo_F', 'QS']
for nome in ('Camiseta_basica_base', 'Polo_base'):
    for o in col.objects: o.hide_viewport = o.hide_render = (o.name != nome)
    foto.ver(f'q5_{nome}_frente', G, 'frente', perto=((0, 0, 0.92), 1.0))
    foto.ver(f'q5_{nome}_34', G, '34', perto=((0, 0, 0.92), 1.0))
    foto.ver(f'q5_{nome}_gola', G, 'frente', perto=((0, -0.03, 1.12), 0.30))
    foto.ver(f'q5_{nome}_manga', G, 'frente', perto=((0.24, 0.0, 1.0), 0.30))
bpy.ops.wm.save_mainfile()
