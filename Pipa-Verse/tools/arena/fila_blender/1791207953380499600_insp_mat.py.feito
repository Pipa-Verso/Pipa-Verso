import bpy, os
for nome in ("Palm_Tree_by_00amza", "mata_folha_A", "Poste.001"):
    m = bpy.data.materials.get(nome)
    if not m: print("sem", nome); continue
    print(nome, "nodes:", [(n.type, n.image.name if getattr(n, 'image', None) else '') for n in m.node_tree.nodes])
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and n.image:
            im = n.image; print("   img", im.filepath, "packed", bool(im.packed_file), "existe", os.path.exists(bpy.path.abspath(im.filepath)), im.size[:])
me = bpy.data.meshes["palmeira"]; print("palmeira uv", len(me.uv_layers), "faces", len(me.polygons))
