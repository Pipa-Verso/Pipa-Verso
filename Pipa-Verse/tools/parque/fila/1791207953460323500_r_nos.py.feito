import bpy
for n in ["tri_reboco_fc7446_0.95_0.8_n", "tri_asfalto_8d8d8d_1_2.3333333333333335_s", "tri_grama_ffffff_1_1_n"]:
    m = bpy.data.materials.get(n)
    print("==", n, m.diffuse_color[:])
    for nd in m.node_tree.nodes:
        ins = {i.name: (tuple(round(x,3) for x in i.default_value) if hasattr(i.default_value, "__len__") else round(i.default_value,3)) for i in nd.inputs if hasattr(i, "default_value") and not i.is_linked and i.name in ("Base Color","Roughness","Scale","Fac","Color2","B","Strength","Metallic")}
        print("  ", nd.type, nd.name, getattr(nd, "blend_type", ""), getattr(nd, "projection_blend", ""), ins)
    for l in m.node_tree.links: print("    ", l.from_node.name, l.from_socket.name, "->", l.to_node.name, l.to_socket.name)
