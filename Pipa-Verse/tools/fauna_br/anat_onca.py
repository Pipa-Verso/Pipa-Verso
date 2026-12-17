import bpy, bmesh
g = bpy.data.objects["Onca"]; vs = [v.co for v in g.data.vertices]
bm = bmesh.new(); bm.from_mesh(g.data); vis = set(); ilhas = []
for v in bm.verts:
    if v.index in vis: continue
    p = [v]; il = []
    while p:
        a = p.pop()
        if a.index in vis: continue
        vis.add(a.index); il.append(a.index); p += [e.other_vert(a) for e in a.link_edges]
    ilhas.append(len(il))
bm.free(); print("ilhas", sorted(ilhas, reverse=True)[:8])
ymin = min(v.y for v in vs); print("focinho", round(ymin, 3), "rabo", round(max(v.y for v in vs), 3), "alt", round(max(v.z for v in vs), 3))
for X0 in (0.07,):
    for z0 in [i / 50 for i in range(0, 25)]:
        lin = []
        for nome, (ya, yb) in (("F", (-0.60, -0.15)), ("T", (0.05, 0.60))):
            f = [v for v in vs if z0 <= v.z < z0 + 0.02 and ya < v.y < yb and v.x > X0]
            if f: lin.append(f"{nome} y {min(v.y for v in f):+.3f}..{max(v.y for v in f):+.3f} meio {sum(v.y for v in f)/len(f):+.3f} x {sum(v.x for v in f)/len(f):.3f}")
        print(f"z{z0:.2f} " + " | ".join(lin))
for i in range(0, 46):
    y0 = ymin + i * 0.04; f = [v for v in vs if y0 <= v.y < y0 + 0.04 and abs(v.x) < 0.04]
    if f: print(f"y{y0:+.3f} z {min(v.z for v in f):.3f}..{max(v.z for v in f):.3f}")
