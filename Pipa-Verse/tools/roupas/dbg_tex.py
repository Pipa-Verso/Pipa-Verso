import bpy
o = bpy.data.objects['Ref_tenis_F_0_roupa']
for m in o.data.materials:
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and n.image: print('TEX', n.image.filepath, tuple(n.image.size))
print('UV', [u.name for u in o.data.uv_layers])
