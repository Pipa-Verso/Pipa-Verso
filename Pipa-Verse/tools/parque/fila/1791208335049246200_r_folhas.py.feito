import bpy
for m in bpy.data.materials:
    if not m.use_nodes or not m.name.startswith("mata_folha"): continue
    nt = m.node_tree; bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    ti = next((n for n in nt.nodes if n.type == 'TEX_IMAGE'), None)
    print(m.name, "alpha ligado" if bs.inputs["Alpha"].is_linked else "sem alpha", ti and ti.image.name)
    if ti and not bs.inputs["Alpha"].is_linked:
        nt.links.new(ti.outputs["Alpha"], bs.inputs["Alpha"])
    if hasattr(m, "surface_render_method"): m.surface_render_method = 'DITHERED'
    m.use_backface_culling = False
print("ok")
