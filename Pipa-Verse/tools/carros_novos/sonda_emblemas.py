# Lista as ilhas das peças de emblema (Carbadges) e das placas de cada carro: posição relativa no carro, tamanho, normal
import bpy, bmesh, json, os
from mathutils import Vector
rel = {}
for col in bpy.data.collections["Carros_Novos"].children:
    objs = [o for o in col.all_objects if o.type == "MESH"]
    if not objs or col.name in ("Onibus_town", "Botijao"):
        continue
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    r = {"bbox": [list(mn), list(mx)], "emblemas": [], "placas": []}
    for o in objs:
        mats = [m.name for m in o.data.materials if m]
        tipo = "emblemas" if any("Carbadges" in m for m in mats) else "placas" if any("Numberplates" in m for m in mats) else None
        if not tipo:
            continue
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
        bm.verts.ensure_lookup_table()
        vistos = set()
        for v in bm.verts:
            if v.index in vistos:
                continue
            ilha, pilha = [], [v]
            vistos.add(v.index)
            while pilha:
                a = pilha.pop(); ilha.append(a)
                for e in a.link_edges:
                    b = e.other_vert(a)
                    if b.index not in vistos:
                        vistos.add(b.index); pilha.append(b)
            cs = [a.co for a in ilha]
            c = sum(cs, Vector()) / len(cs)
            t = Vector((max(p.x for p in cs) - min(p.x for p in cs), max(p.y for p in cs) - min(p.y for p in cs), max(p.z for p in cs) - min(p.z for p in cs)))
            faces = {f for a in ilha for f in a.link_faces}
            n = sum((f.normal * f.calc_area() for f in faces), Vector())
            n = n.normalized() if n.length else n
            rel_c = [(c[i] - mn[i]) / max(mx[i] - mn[i], 1e-6) for i in range(3)]
            r[tipo].append({"obj": o.name, "centro": [round(x, 3) for x in c], "rel": [round(x, 2) for x in rel_c],
                            "tam_cm": [round(x * 100, 1) for x in t], "normal": [round(x, 2) for x in n], "verts": len(ilha)})
        bm.free()
    rel[col.name] = r
with open(os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", "tools", "carros_novos", "emblemas.json"), "w") as f:
    json.dump(rel, f, indent=1)
for k, r in rel.items():
    print("==", k)
    for e in r["emblemas"]:
        print("  E", e["rel"], e["tam_cm"], e["normal"])
    for e in r["placas"]:
        print("  P", e["rel"], e["tam_cm"], e["normal"], e["verts"])
