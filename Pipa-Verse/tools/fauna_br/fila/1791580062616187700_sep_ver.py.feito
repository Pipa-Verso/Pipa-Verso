import bpy
for b in ("Capivara", "Quati", "Tatu"):
    for m in bpy.data.objects[b].data.materials:
        for n in m.node_tree.nodes:
            if n.type in ('SEPARATE_COLOR', 'SEPRGB'):
                print(b, [(o.name, [l.to_socket.name for l in o.links]) for o in n.outputs if o.links])
