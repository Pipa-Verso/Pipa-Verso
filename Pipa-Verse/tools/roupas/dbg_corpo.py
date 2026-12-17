import bpy
for cn in ('Corpo_F', 'Corpo_M'):
    for o in bpy.data.collections[cn].objects:
        if o.type != 'MESH': continue
        ms = []
        for m in o.data.materials:
            if not m: continue
            ims = [(n.image.name, n.image.has_data or n.image.filepath) for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image] if m.use_nodes else []
            ms.append((m.name, m.blend_method if hasattr(m,'blend_method') else '', ims))
        print(cn, o.name, o.get('papel'), o.hide_viewport, ms)
