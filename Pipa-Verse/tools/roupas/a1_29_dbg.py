import bpy, bmesh, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa
o = bpy.data.objects['A1_Jaqueta']; bm = bmesh.new(); bm.from_mesh(o.data)
for l in camisa.lacos_borda(bm):
    if len(l) < 10: print('laco', len(l), [tuple(round(c, 3) for c in v.co) for v in l])
bm.normal_update()
# vértices dobrados: normal oposta à média dos vizinhos
ruins = []
for v in bm.verts:
    if 0.11 < abs(v.co.x) < 0.22 and 0.93 < v.co.z < 1.06:
        ns = [f.normal for f in v.link_faces]
        if len(ns) < 2: continue
        m = sum(ns, ns[0] * 0).normalized()
        if min(n.dot(m) for n in ns) < 0.3: ruins.append(v)
print('dobrados', len(ruins), [tuple(round(c, 3) for c in v.co) for v in ruins[:12]])
