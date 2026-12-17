import bpy
D = r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/Elevator_t3.blend"
with bpy.data.libraries.load(D, link=False) as (src, dst):
    print("cenas", src.scenes, "objetos", len(src.objects), "materiais", src.materials, "imagens", src.images, "malhas", len(src.meshes), "node_groups", src.node_groups)
    dst.materials = list(src.materials); dst.images = list(src.images)
for m in dst.materials:
    if m is None: continue
    print("MAT", m.name, "users", m.users, "use_nodes", m.use_nodes)
    if m.node_tree:
        for n in m.node_tree.nodes:
            extra = ""
            if n.type == 'TEX_IMAGE': extra = f"img={n.image.name if n.image else None} {n.image.filepath if n.image else ''} packed={bool(n.image and n.image.packed_file)} size={tuple(n.image.size) if n.image else ''}"
            if n.type == 'BSDF_PRINCIPLED': extra = f"cor={tuple(round(c,2) for c in n.inputs['Base Color'].default_value)} metal={n.inputs['Metallic'].default_value:.2f} rug={n.inputs['Roughness'].default_value:.2f}"
            print("   ", n.type, n.name, extra, "ligado" if any(l for s in n.outputs for l in s.links) else "")
for i in dst.images:
    if i: print("IMG", i.name, i.filepath, "packed", bool(i.packed_file), i.size[:], i.source)
