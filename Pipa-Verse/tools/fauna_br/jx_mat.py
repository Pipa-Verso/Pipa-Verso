import bpy
for n_ in ("aiStandardSurface.007", "Lengua.007", "Ojos.007", "dientes.007"):
    m = bpy.data.materials[n_]; print("==", n_)
    for n in m.node_tree.nodes:
        img = n.image.name + f" {n.image.size[:]}" if getattr(n, "image", None) else ""
        outs = [(o.name, [(l.to_node.name, l.to_socket.name) for l in o.links]) for o in n.outputs if o.links]
        ins = [(i.name, tuple(round(x, 3) for x in i.default_value) if hasattr(i.default_value, "__len__") else round(i.default_value, 3)) for i in n.inputs if not i.links and i.name in ("Base Color", "Roughness", "Metallic", "Alpha", "IOR", "Transmission Weight", "Coat Weight")] if n.type == 'BSDF_PRINCIPLED' else ""
        print(" ", n.type, n.name, img, outs, ins)
