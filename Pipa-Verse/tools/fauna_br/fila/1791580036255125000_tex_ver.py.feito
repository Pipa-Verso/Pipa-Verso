import bpy
for b in ("Capivara", "Quati", "Tatu", "Gamba"):
    for m in bpy.data.objects[b].data.materials:
        for n in m.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image:
                dst = []
                for l in n.outputs[0].links:
                    s = l.to_socket; nd = l.to_node; dst.append(f"{nd.type}:{s.name}" + (f"->{nd.outputs[0].links[0].to_socket.name}" if nd.type in ('NORMAL_MAP', 'SEPARATE_COLOR', 'SEPRGB') and nd.outputs[0].links else ""))
                for o in n.outputs[1:]:
                    for l in o.links: dst.append(f"alpha->{l.to_socket.name}")
                print(b, m.name, n.image.name, n.image.size[:], n.image.colorspace_settings.name, dst)
