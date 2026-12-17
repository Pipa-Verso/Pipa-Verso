import bpy, json
from mathutils import Vector
ob = bpy.data.objects["Postes_ornamentais"]
me = ob.data; mw = ob.matrix_world
# componentes conexas
import collections
adj = collections.defaultdict(list)
for e in me.edges: a, b = e.vertices; adj[a].append(b); adj[b].append(a)
vis = [False] * len(me.vertices); comps = []
for s in range(len(me.vertices)):
    if vis[s]: continue
    pilha = [s]; vis[s] = True; cs = []
    while pilha:
        v = pilha.pop(); cs.append(v)
        for w in adj[v]:
            if not vis[w]: vis[w] = True; pilha.append(w)
    comps.append(cs)
# cada poste = 5 cilindros; agrupa por xy
pts = []
for cs in comps:
    co = [mw @ me.vertices[i].co for i in cs]
    x = sum(p.x for p in co) / len(co); y = sum(p.y for p in co) / len(co); z0 = min(p.z for p in co)
    if not any(abs(x - q[0]) < 0.3 and abs(y - q[1]) < 0.3 for q in pts): pts.append([x, y, z0])
    else:
        q = next(q for q in pts if abs(x - q[0]) < 0.3 and abs(y - q[1]) < 0.3); q[2] = min(q[2], z0)
print("postes de luz:", len(pts))
json.dump(pts, open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\ln_postes_luz.json", "w"))
print("bbox x", min(p[0] for p in pts), max(p[0] for p in pts), "y", min(p[1] for p in pts), max(p[1] for p in pts))

