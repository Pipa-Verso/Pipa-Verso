import bpy
raiz = bpy.data.objects["CASA_Predio1"]
mats = {s.material for o in raiz.children_recursive if o.type == 'MESH' for s in o.material_slots if s.material}
for m in mats:
    for n in (m.node_tree.nodes if m.use_nodes else []):
        if n.type == 'TEX_IMAGE':
            im = n.image
            print(m.name, "->", im.name if im else None, im.size[:] if im else None, im.has_data if im else None, im.filepath if im else None)
