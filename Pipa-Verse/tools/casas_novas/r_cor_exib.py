import bpy
n = 0
for m in bpy.data.materials:
    if "_v" in m.name and m.use_nodes and m.node_tree.nodes.get("Principled BSDF"):
        b = m.node_tree.nodes["Principled BSDF"].inputs["Base Color"]
        if not b.links: m.diffuse_color = tuple(b.default_value); n += 1
print("cores de exibição", n)
