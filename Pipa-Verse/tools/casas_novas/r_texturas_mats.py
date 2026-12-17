# Salva uma miniatura da textura de cor de cada material de cada modelo (para escolher as paredes).
import bpy, os
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\casas_novas\mats"
os.makedirs(PASTA, exist_ok=True)
for raiz in [o for o in bpy.data.objects if o.name.startswith("CASA_")]:
    ident = raiz.name[5:]
    area = {}
    for o in raiz.children_recursive:
        if o.type != 'MESH': continue
        me = o.data
        for p in me.polygons:
            if p.material_index < len(o.material_slots) and o.material_slots[p.material_index].material:
                m = o.material_slots[p.material_index].material
                area[m] = area.get(m, 0) + p.area * raiz.scale.x ** 2
    for m, a in sorted(area.items(), key=lambda t: -t[1])[:10]:
        tex = None; cor = None
        if m.use_nodes:
            for n in m.node_tree.nodes:
                if n.type == 'BSDF_PRINCIPLED':
                    cor = tuple(round(v, 2) for v in n.inputs['Base Color'].default_value[:3])
                    for l in n.inputs['Base Color'].links:
                        nd = l.from_node
                        while nd and nd.type != 'TEX_IMAGE' and nd.inputs:
                            ls = [x for i in nd.inputs for x in i.links]
                            nd = ls[0].from_node if ls else None
                        if nd and nd.type == 'TEX_IMAGE': tex = nd.image
        arq = ""
        if tex:
            im = tex.copy(); im.scale(128, 128)
            arq = os.path.join(PASTA, f"{ident}__{m.name}.png".replace(":", "_").replace("/", "_"))
            im.filepath_raw = arq; im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
        print(f"{ident:12s} {m.name[:38]:38s} area {a:8.1f} m2 cor {cor} tex {tex.name if tex else '-'}")
