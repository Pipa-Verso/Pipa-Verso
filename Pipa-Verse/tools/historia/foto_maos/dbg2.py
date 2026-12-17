AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/foto_maos"
exec(open(AQUI + "/segurar_foto_pinca.py", encoding="utf-8").read())
import json
y = json.load(open(AQUI + "/pinca3.json")); Mp = pose3(0, y)
dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); Wmx = MESH.matrix_world; inv = Mp.inverted()
loc = {i: inv @ (Wmx @ v.co) for i, v in enumerate(me.vertices) if DONO[i].startswith("RightHand")}
from collections import Counter
c = Counter(); zs = Counter()
for e in me.edges:
    a, b = e.vertices
    if a in loc and b in loc and (loc[a].z > 0) != (loc[b].z > 0):
        t = loc[a].z / (loc[a].z - loc[b].z); x = loc[a].x + (loc[b].x - loc[a].x) * t; yy = loc[a].y + (loc[b].y - loc[a].y) * t
        if abs(x) <= W / 2 and abs(yy) <= H / 2: c[DONO[a]] += 1
print(dict(c))
print("pol", inv @ ponta("RightHandThumb3"), "ind", inv @ ponta("RightHandIndex3"))
MESH.evaluated_get(dg).to_mesh_clear()
