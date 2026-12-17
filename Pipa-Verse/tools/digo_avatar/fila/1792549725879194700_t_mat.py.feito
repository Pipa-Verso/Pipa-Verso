import bpy
m = bpy.data.objects['Digo_novo_malha']
mat = m.material_slots[0].material
for n in mat.node_tree.nodes:
    print(n.type, n.name, getattr(n,'image',None) and (n.image.name, n.image.size[:], n.image.filepath))
print(len(m.data.uv_layers), [u.name for u in m.data.uv_layers], len(m.data.polygons))
print([vg.name for vg in m.vertex_groups][:80])
