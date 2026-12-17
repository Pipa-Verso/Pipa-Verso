import bpy
nomes = ['Digo_genies_6_pele','Digo_cabeca','Camiseta_Digo_M','Bermuda_Digo_M','Tenis_Digo_M','Meia_Digo_M'] + [o.name for n in (1,2,3) for o in bpy.data.collections[f'Digo_conj{n}'].objects]
for n in nomes:
    o = bpy.data.objects[n]; me = o.data
    sk = [k.name for k in me.shape_keys.key_blocks] if me.shape_keys else []
    mats = []
    for m in me.materials:
        ims = [(nd.label or nd.name, nd.image.filepath if nd.image else None) for nd in m.node_tree.nodes if nd.type=='TEX_IMAGE'] if m and m.use_nodes else []
        mats.append((m.name if m else None, ims))
    print(n, 'faces', len(me.polygons), 'verts', len(me.vertices), 'parent', o.parent.name if o.parent else None,
          'mods', [(m.type, m.name, getattr(m,'object',None) and m.object.name) for m in o.modifiers], 'sk', sk[:20], len(sk), 'vg', len(o.vertex_groups))
    for mm in mats: print('   ', mm)
a = bpy.data.objects['Esq_Digo_genies']; print('ossos', len(a.data.bones), [b.name for b in a.data.bones][:12], a.matrix_world.to_scale(), a.location)
