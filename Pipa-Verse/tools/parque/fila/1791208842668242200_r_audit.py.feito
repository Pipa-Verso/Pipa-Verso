import bpy, collections
usados = collections.Counter()
for cn in ["Chao", "Campo", "Caminhos", "Alameda", "Palco", "Bosque", "Lago", "Pavilhao", "Perimetro", "Cidade_borda"]:
    for o in bpy.data.collections[cn].all_objects:
        if o.type != 'MESH': continue
        for sl in o.material_slots:
            if sl.material: usados[sl.material.name] += 1
sem = []
for n, c in usados.most_common():
    m = bpy.data.materials[n]
    tem = m.use_nodes and any(x.type == 'TEX_IMAGE' and x.image for x in m.node_tree.nodes)
    print(("OK " if tem else "-- ") + n, c)
