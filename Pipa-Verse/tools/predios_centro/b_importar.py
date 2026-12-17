# [19/10/2026] Blender (fila_predios): importa os 60 prédios de cenarios/Casas/Predios, um por coleção, enfileirados numa
# grade de 70 m, e grava analise.json com cada malha (caixa no mundo, vértices, materiais) para achar rua/calçada/chão
# que vieram junto no arquivo. Não apaga nada ainda.
import bpy, os, json, glob
from mathutils import Vector
P = r"D:\Pipa Verse\Pipa-Verse\cenarios\Casas\Predios"
OUT = r"D:\Pipa Verse\Pipa-Verse\tools\predios_centro\analise.json"
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
arqs = sorted(glob.glob(os.path.join(P, "*.glb")))
res = {}
for i, a in enumerate(arqs):
    nome = os.path.splitext(os.path.basename(a))[0]
    col = bpy.data.collections.new(nome[:60]); bpy.context.scene.collection.children.link(col)
    lc = bpy.context.view_layer.layer_collection.children[col.name]; bpy.context.view_layer.active_layer_collection = lc
    antes = set(bpy.data.objects)
    try: bpy.ops.import_scene.gltf(filepath=a)
    except Exception as e: res[nome] = {"erro": str(e)}; continue
    novos = [o for o in bpy.data.objects if o not in antes]
    malhas = []
    bpy.context.view_layer.update()
    for o in novos:
        if o.type != "MESH": continue
        cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
        mn = [min(c[k] for c in cs) for k in range(3)]; mx = [max(c[k] for c in cs) for k in range(3)]
        malhas.append({"obj": o.name, "v": len(o.data.vertices), "min": mn, "max": mx,
                       "mats": [m.name for m in o.data.materials if m]})
    res[nome] = {"col": col.name, "malhas": malhas}
    # enfileira na grade (raiz sem pai)
    if malhas:
        mn = [min(m["min"][k] for m in malhas) for k in range(3)]; mx = [max(m["max"][k] for m in malhas) for k in range(3)]
        res[nome]["min"] = mn; res[nome]["max"] = mx
        off = Vector(((i % 10) * 70 - (mn[0] + mx[0]) / 2, (i // 10) * 70 - (mn[1] + mx[1]) / 2, -mn[2]))
        for o in novos:
            if o.parent is None: o.location += off
    print(i, nome, len(malhas), flush=True)
json.dump(res, open(OUT, "w", encoding="utf8"), ensure_ascii=False, indent=0)
print("importados", len(arqs))
