import bpy, bmesh
g = bpy.data.objects["Gamba"]; vs = [v.co.copy() for v in g.data.vertices]
for c in bpy.data.collections: c.hide_viewport = (c.name != "Gamba_jogo")
bm = bmesh.new(); bm.from_mesh(g.data); vis = set(); ilhas = []
for v in bm.verts:
    if v.index in vis: continue
    p = [v]; il = []
    while p:
        a = p.pop()
        if a.index in vis: continue
        vis.add(a.index); il.append(a.index); p += [e.other_vert(a) for e in a.link_edges]
    ilhas.append(il)
bm.free(); ilhas.sort(key=len, reverse=True)
for il in ilhas[:8]:
    cs = [vs[i] for i in il]; print("ilha", len(il), "x", round(min(c.x for c in cs),3), round(max(c.x for c in cs),3), "y", round(min(c.y for c in cs),3), round(max(c.y for c in cs),3), "z", round(min(c.z for c in cs),3), round(max(c.z for c in cs),3), "mat", g.data.materials[g.data.polygons[[p.index for p in g.data.polygons if il[0] in p.vertices][0]].material_index].name)
print("total ilhas", len(ilhas)); ymin = min(v.y for v in vs); print("focinho", round(ymin,3), "rabo", round(max(v.y for v in vs),3), "alt", round(max(v.z for v in vs),3))
for z0 in [i / 100 for i in range(0, 16)]:
    lin = []
    for nome, (ya, yb) in (("F", (-0.20, -0.06)), ("T", (-0.04, 0.12))):
        f = [v for v in vs if z0 <= v.z < z0 + 0.01 and ya < v.y < yb and 0.008 < v.x < 0.08]
        if f: lin.append(f"{nome} y{sum(v.y for v in f)/len(f):+.3f} x{sum(v.x for v in f)/len(f):+.3f} ({min(v.y for v in f):+.3f}..{max(v.y for v in f):+.3f}) n{len(f)}")
    print(f"z{z0:.2f} " + " | ".join(lin))
for i in range(0, 34):
    y0 = ymin + i * 0.02; f = [v for v in vs if y0 <= v.y < y0 + 0.02 and abs(v.x) < 0.02]
    if f: print(f"y{y0:+.3f} z {min(v.z for v in f):.3f}..{max(v.z for v in f):.3f}")
