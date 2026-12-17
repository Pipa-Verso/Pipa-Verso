import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, camiseta, foto; importlib.reload(camisa); importlib.reload(camiseta); importlib.reload(foto)
alvo = r"D:/Pipa Verse/Pipa-Verse/Roupas/Quebrada/Camisetas_Jotaz.blend"
import os
if os.path.basename(bpy.data.filepath) != 'Camisetas_Jotaz.blend':
    bpy.ops.wm.save_mainfile()
    for cn in ('Gari', 'Gari_M', 'Policial', 'Policial_F'):
        c = bpy.data.collections.get(cn)
        if c:
            for o in list(c.objects): bpy.data.objects.remove(o)
            bpy.data.collections.remove(c)
    bpy.ops.wm.save_as_mainfile(filepath=alvo)
print('arquivo', bpy.data.filepath)
col = bpy.data.collections.get('Jotaz') or bpy.data.collections.new('Jotaz')
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
bm = camiseta.montar()
old = bpy.data.objects.get('Camiseta_jotaz_base')
if old: bpy.data.objects.remove(old)
o = camisa.objeto('Camiseta_jotaz_base', bm, 'Jotaz', (0.08, 0.08, 0.09, 1))
cores = {0: (0.08, 0.08, 0.09, 1), 9: (0.9, 0.9, 0.9, 1), 10: (0.08, 0.08, 0.09, 1), 11: (0.9, 0.9, 0.9, 1)}
ordem = sorted(cores); o.data.materials.clear()
for k in ordem:
    m = bpy.data.materials.get(f'ver_jz_{k}') or bpy.data.materials.new(f'ver_jz_{k}'); m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = cores[k]; m.use_backface_culling = False; o.data.materials.append(m)
la = o.data.attributes.get('peca')
for p in o.data.polygons: p.material_index = ordem.index(la.data[p.index].value) if la.data[p.index].value in ordem else 0
print('JZ', len(o.data.vertices), 'vért', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
foto.hdri()
G = ['Corpo_F', 'Jotaz']
foto.ver('q1_frente', G, 'frente', perto=((0, 0, 0.92), 0.85))
foto.ver('q1_costas', G, 'costas', perto=((0, 0, 0.92), 0.85))
foto.ver('q1_34', G, '34', perto=((0, 0, 0.92), 0.85))
foto.ver('q1_gola', G, 'frente', perto=((0, -0.03, 1.16), 0.22))
foto.ver('q1_gola34', G, '34', perto=((0, -0.02, 1.16), 0.22))
foto.ver('q1_manga', G, 'frente', perto=((0.25, 0.0, 1.0), 0.30))
bpy.ops.wm.save_mainfile()
