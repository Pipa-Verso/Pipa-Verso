import bpy
for k in ("DD", "TE"):
    o = bpy.data.objects["Onibus_Roda_" + k]
    for m in o.data.materials:
        b = m.node_tree.nodes.get("Principled BSDF") if m.use_nodes else None
        tex = [n.image.name for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image] if m.use_nodes else []
        print(k, m.name, tuple(round(x, 2) for x in b.inputs["Base Color"].default_value) if b else None, tex)
