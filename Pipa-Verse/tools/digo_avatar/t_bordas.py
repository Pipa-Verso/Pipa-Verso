import bpy, numpy as np, bmesh
ob = bpy.data.objects['G_rosto']; bm = bmesh.new(); bm.from_mesh(ob.data)
bd = [e for e in bm.edges if e.is_boundary]
# agrupar em laços
adj = {}
for e in bd:
    a,b = e.verts; adj.setdefault(a.index,[]).append(b.index); adj.setdefault(b.index,[]).append(a.index)
vistos=set(); lacos=[]
for v0 in adj:
    if v0 in vistos: continue
    pilha=[v0]; comp=[]
    while pilha:
        v=pilha.pop()
        if v in vistos: continue
        vistos.add(v); comp.append(v); pilha += adj[v]
    lacos.append(comp)
co = np.array([v.co for v in bm.verts])
for L in lacos:
    p = co[L]; print(len(L), 'centro', p.mean(0).round(4), 'min', p.min(0).round(4), 'max', p.max(0).round(4))
import json
json.dump([[int(i) for i in L] for L in lacos], open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/g_rosto_lacos.json","w"))
