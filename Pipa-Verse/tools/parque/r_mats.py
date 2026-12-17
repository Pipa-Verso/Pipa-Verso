import bpy
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    nomes = list(src.materials)
quer = [n for n in nomes if n.startswith(("tri_", "degrau", "Lona", "Aluminio", "ferro", "chapa", "liso_", "Poste")) and not n.startswith("tri_pintado_textura")][:80]
print(len(nomes), "materiais;", len(quer), "candidatos")
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    dst.materials = quer
for m in dst.materials:
    if not m: continue
    imgs = []; mapping = []
    if m.use_nodes:
        for n in m.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image: imgs.append((n.image.name, n.image.filepath[-60:], n.projection, n.inputs[0].is_linked))
            if n.type in ('MAPPING', 'TEX_COORD'): mapping.append(n.type + (str(tuple(round(x,2) for x in n.inputs['Scale'].default_value)) if n.type == 'MAPPING' else ""))
    print(m.name, imgs, mapping)
