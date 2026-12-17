import bpy
for n in ("Parede_3", "Parede_0", "Tatame", "Laje_cobertura"):
    m = bpy.data.materials[n]; mix = [x for x in m.node_tree.nodes if x.bl_idname == "ShaderNodeMix"]
    print(n, "tinta", [round(v, 3) for v in m.get("tinta", [])], "B", [round(v, 3) for v in mix[0].inputs[7].default_value] if mix else None)
