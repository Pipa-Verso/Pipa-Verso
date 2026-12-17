# Tira os restos curtos da faixa lisa da antiga escada (arremate de cima, sob o parapeito) nas cópias "_elev" da Marquise.
import bpy, bmesh, json
from mathutils import Vector
t = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/elevador/torres.json", encoding="utf-8"))
faces = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/elevador/faces.json"))
for k, d in t.items():
    T = k.split("_")[1]
    if T == "T8": continue
    e = [p for nm, p in d["pecas"].items() if nm.startswith("EscadaMao")][0]
    c = [p for nm, p in d["pecas"].items() if nm.startswith("Corpo")][0]
    fe = faces[T]["face_escada"]
    nrm = {"N": Vector((0, 1)), "S": Vector((0, -1)), "L": Vector((1, 0)), "O": Vector((-1, 0))}[fe]; tan = Vector((-nrm.y, nrm.x))
    ec = Vector(((e["min"][0] + e["max"][0]) / 2, (e["min"][1] + e["max"][1]) / 2))
    borda = {"N": c["max"][1], "S": c["min"][1], "L": c["max"][0], "O": c["min"][0]}[fe]
    a = Vector((ec.x, borda)) if fe in "NS" else Vector((borda, ec.y))
    teto = e["max"][2]
    marqs = [o for o in bpy.data.objects if o.name.startswith("Marquise") and o.name.endswith("_elev") and (o.get("torre") == T or (T == "T3" and o.get("torre") is None))]
    tirou = 0
    for o in marqs:
        M = o.matrix_world; bm = bmesh.new(); bm.from_mesh(o.data)
        def resto(f):
            for v in f.verts:
                w = M @ v.co; q = Vector((w.x, w.y)) - a
                if abs(q.dot(tan)) > 0.85 or not (-0.05 <= q.dot(nrm) <= 0.3) or not (4.4 <= w.z <= teto + 0.2): return False
            return True
        rm = [f for f in bm.faces if resto(f)]
        bmesh.ops.delete(bm, geom=rm, context='FACES'); bm.to_mesh(o.data); bm.free(); tirou += len(rm)
    print(T, "restos da faixa tirados:", tirou, [o.name for o in marqs])
