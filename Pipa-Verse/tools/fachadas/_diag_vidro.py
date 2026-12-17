import bpy
print(bpy.app.version_string)
m = bpy.data.materials["MAT_ReeloPipas_Vidro"]; b = m.node_tree.nodes["Principled BSDF"]
print("alpha", b.inputs["Alpha"].default_value, "metodo", getattr(m, "surface_render_method", None), getattr(m, "blend_method", None), "transm", b.inputs.get("Transmission Weight").default_value if b.inputs.get("Transmission Weight") else None)
print([ (o.name, round(o.dimensions.y,3)) for o in bpy.data.objects if o.name.startswith("Vitrine_Vidro_Vidro_")][:3])
f = bpy.data.materials["MAT_ReeloPipas_FundoLoja"]; print("fundo", tuple(round(c,2) for c in f.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value))
print([o.name for o in bpy.data.objects if "Liso" in o.name or "PortaAco" in o.name])
