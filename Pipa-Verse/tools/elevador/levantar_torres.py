# Levanta as 12 torres do Centro_Reelo.blend (só leitura) para generalizar a entrada + elevador.
import bpy, mathutils, json
ORIG = r"D:/Pipa Verse/Pipa-Verse/cenarios/Mapa Relo City/Centro/Centro_Reelo.blend"
with bpy.data.libraries.load(ORIG, link=False) as (src, dst):
    dst.objects = [n for n in src.objects]
todos = [o for o in dst.objects if o]
col = bpy.data.collections.new("_levantamento"); bpy.context.scene.collection.children.link(col)
for o in todos: col.objects.link(o)
bpy.context.view_layer.update()
def desc(o):
    r = [o]
    for c in o.children: r += desc(c)
    return r
res = {}
for t in sorted([o for o in todos if o.name.startswith("Torre_T")], key=lambda o: int(o.name.split("_")[1][1:])):
    ps = desc(t); d = {"raiz": t.name, "loc_unity": [round(t.location.x + 371.0, 2), round(t.location.y + 371.5, 2)], "pecas": {}}
    for o in ps:
        if o.type != 'MESH': continue
        bb = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
        mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
        d["pecas"][o.name] = {"min": [round(mn[0] + 371, 2), round(mn[1] + 371.5, 2), round(mn[2], 2)], "max": [round(mx[0] + 371, 2), round(mx[1] + 371.5, 2), round(mx[2], 2)],
                              "faces": len(o.data.polygons), "mats": [m.name for m in o.data.materials if m], "escada": "escada_mao" in o.keys()}
    res[t.name] = d
json.dump(res, open(r"D:/Pipa Verse/Pipa-Verse/tools/elevador/torres.json", "w", encoding="utf-8"), indent=1, ensure_ascii=False)
for k, d in res.items():
    print(k, d["loc_unity"], {n: (p["min"], p["max"]) for n, p in d["pecas"].items() if n.startswith(("Corpo", "CasaMaq", "Terreo", "EscadaMao"))})
bpy.data.batch_remove(todos); bpy.data.collections.remove(col)
