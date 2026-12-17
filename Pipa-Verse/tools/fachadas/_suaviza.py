import bpy
n = 0
for m in bpy.data.materials:
    if m.get("tipo_textura") == "pintura":
        m.node_tree.nodes["TX_normalmap"].inputs["Strength"].default_value = 0.15; n += 1
for im in bpy.data.images:
    if im.filepath and "fachadas" in im.filepath and "texturas" in im.filepath: im.reload()
print("pintura suavizada em", n, "materiais")
