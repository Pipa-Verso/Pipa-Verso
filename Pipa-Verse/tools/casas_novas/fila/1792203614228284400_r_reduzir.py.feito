# Reduz triângulos só das peças decorativas pesadas (grades de ferro, árvores, metais/louças internos).
# A malha nova substitui a antiga em TODOS os objetos que a usam (originais e variantes de cor).
import bpy
ALVOS = {  # modelo: {material: fração mantida}
    "Praca_Casa1": {"Fer_forgé": 0.06},
    "Praca_Casa2": {"Bark_Mat": 0.04, "Bodhi_front_2_Mat": 0.3},
    "Predio1": {"Metal_-_Acero_Inoxidable": 0.12, "Cermico_-_Porcelana": 0.15, "Pintura-_Gris_Oscuro": 0.35, "Pintura-_Titanio_Blanco": 0.5},
}
dg = bpy.context.evaluated_depsgraph_get()
for ident, regras in ALVOS.items():
    raiz = bpy.data.objects["CASA_" + ident]
    feitos = {}
    antes = depois = 0
    for o in raiz.children_recursive:
        if o.type != 'MESH' or o.data.name in feitos: continue
        mats = [s.material.name for s in o.material_slots if s.material]
        frac = min([regras[m] for m in mats if m in regras], default=None)
        if frac is None: continue
        n0 = sum(len(p.vertices) - 2 for p in o.data.polygons)
        if n0 < 2000: continue
        md = o.modifiers.new("reduzir", 'DECIMATE'); md.ratio = frac; md.use_collapse_triangulate = True
        dg.update()
        nova = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        o.modifiers.remove(md)
        velha = o.data; nova.name = velha.name + "_red"
        for u in [x for x in bpy.data.objects if x.data == velha]: u.data = nova
        feitos[velha.name] = nova
        n1 = sum(len(p.vertices) - 2 for p in nova.polygons)
        antes += n0; depois += n1
    print(ident, "peças reduzidas", len(feitos), "tris", antes, "->", depois)
