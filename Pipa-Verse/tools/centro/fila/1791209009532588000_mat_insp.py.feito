import bpy
for o in bpy.data.collections["Teste_arvores"].all_objects:
    if o.type != 'MESH': continue
    for m in o.data.materials:
        if not m or m.get("_visto"): continue
        m["_visto"] = 1
        nt = m.node_tree; bs = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED']
        info = []
        for n in nt.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                img = n.image
                info.append((img.name, img.size[:], img.channels, img.alpha_mode, [l.to_socket.name for l in n.outputs['Alpha'].links], [l.to_socket.name for l in n.outputs['Color'].links]))
        a = bs[0].inputs['Alpha'] if bs else None
        print(o.name, m.name, "render", m.surface_render_method, "alpha_link", bool(a and a.is_linked), "alpha_val", round(a.default_value,2) if a else None, info)
