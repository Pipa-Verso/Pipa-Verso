import bpy
me = bpy.data.meshes["ArvGLB_folhas"]
for m in me.materials:
    nt = m.node_tree
    print(m.name, [(n.bl_idname) for n in nt.nodes])
    tex = [n for n in nt.nodes if n.bl_idname == "ShaderNodeTexImage"][0]
    img = tex.image
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = img
    nt.links.new(t.outputs[0], bs.inputs["Base Color"]); nt.links.new(bs.outputs[0], out.inputs[0])
    bs.inputs["Roughness"].default_value = 0.75
    if "Folhas" in m.name:
        bs.inputs["Subsurface Weight"].default_value = 0.0
    m.use_backface_culling = False
    print("  ->", m.name, img.name)
