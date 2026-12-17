# Importa os 15 modelos novos, cada um na sua coleção, enfileirados no eixo X, e lista peças/materiais/texturas
import bpy, os, json
from mathutils import Vector
PASTA = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Carros\Sem marca"
NOMES = {
    "ukrainer_79_-_low_poly_model": "Ukrainer79_fusca",
    "lasley_67_-_low_poly_model": "Lasley67_fusca2",
    "fairheaven_lt_80_-_low_poly_model": "Fairheaven80_chevette",
    "kiri_86_-_low_poly_model": "Kiri86_voyage",
    "urban_10_-_low_poly_model": "Urban10_kia",
    "lightbody_90_md_flatbed_-_low_poly_model": "Lightbody90_gas",
    "shvan_92_-_low_poly_model": "Shvan92_kombi",
    "urban_10_cop_enforcer_-_low_poly_model": "Urban10_viatura",
    "kiri_94_-_low_poly_model": "Kiri94",
    "milano_95_-_low_poly_model": "Milano95",
    "sialia_sw_68_-_low_poly_model": "Sialia68",
    "conquer_89_pickup_-_low_poly_model": "Conquer89",
    "lct_3000_95_-_low_poly_model": "LCT3000",
    "generic_town_bus": "Onibus_town",
    "gas_cylinder_-_tup": "Botijao",
}
raiz = bpy.data.collections.get("Carros_Novos") or bpy.data.collections.new("Carros_Novos")
if raiz.name not in bpy.context.scene.collection.children:
    bpy.context.scene.collection.children.link(raiz)
rel = {}
x = 0.0
for arq, nome in NOMES.items():
    if bpy.data.collections.get(nome):
        continue
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(PASTA, arq + ".glb"))
    novos = [o for o in bpy.data.objects if o not in antes]
    col = bpy.data.collections.new(nome); raiz.children.link(col)
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    topo = [o for o in novos if o.parent is None]
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in novos if o.type == "MESH" for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    tam = mx - mn
    for o in topo:
        o.location.x += x - mn.x
        o.location.z -= mn.z
    x += tam.x + 2.5
    info = {"tamanho_m": [round(v, 2) for v in tam], "objetos": [], "materiais": {}}
    for o in novos:
        if o.type == "MESH":
            info["objetos"].append(f"{o.name} ({len(o.data.polygons)}f)")
            for m in o.data.materials:
                if m and m.name not in info["materiais"]:
                    imgs = [n.image.name for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image] if m.use_nodes else []
                    info["materiais"][m.name] = imgs
    rel[nome] = info
saida = os.path.join(os.path.dirname(os.path.abspath(PASTA + "/../../../tools/carros_novos/x")), "inventario.json")
with open(saida, "w", encoding="utf-8") as f:
    json.dump(rel, f, ensure_ascii=False, indent=1)
for k, v in rel.items():
    print(k, v["tamanho_m"], len(v["objetos"]), "objs", len(v["materiais"]), "mats")
bpy.ops.wm.save_mainfile()
