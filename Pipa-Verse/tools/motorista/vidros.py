import bpy
for c in ("Fusca", "Chevette", "Kia", "Onibus"):
    for o in bpy.data.collections["Mot_" + c].all_objects:
        if o.type != 'MESH': continue
        for m in o.data.materials:
            if not m or not any(k in m.name.lower() for k in ("glass", "vidro")): continue
            b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m.use_nodes else None
            info = {}
            if b:
                info = {"cor": tuple(round(x, 2) for x in b.inputs["Base Color"].default_value), "alpha": round(b.inputs["Alpha"].default_value, 2),
                        "alpha_ligado": b.inputs["Alpha"].is_linked, "transm": round(b.inputs["Transmission Weight"].default_value, 2), "rough": round(b.inputs["Roughness"].default_value, 2)}
            print(c, o.name[:18], m.name, m.blend_method if hasattr(m, "blend_method") else "", info)
