import bpy
g = bpy.data.objects["Quati"]; g.location = (0, 0, 0); vs = [v.co.copy() for v in g.data.vertices]
for c in bpy.data.collections: c.hide_viewport = (c.name != "Quati_jogo")
ymin = min(v.y for v in vs); ymax = max(v.y for v in vs); print("focinho y", round(ymin,3), "ponta do rabo y", round(ymax,3), "alt", round(max(v.z for v in vs),3))
for z0 in [i / 100 for i in range(0, 22, 2)]:
    lin = []
    for nome, cond in (("DE", lambda v: v.y < 0 and v.x > 0), ("DD", lambda v: v.y < 0 and v.x < 0), ("TE", lambda v: 0 < v.y < 0.2 and v.x > 0), ("TD", lambda v: 0 < v.y < 0.2 and v.x < 0)):
        f = [v for v in vs if z0 <= v.z < z0 + 0.01 and cond(v)]
        if f: lin.append(f"{nome} x{sum(v.x for v in f)/len(f):+.3f} y{sum(v.y for v in f)/len(f):+.3f} ({min(v.y for v in f):+.3f}..{max(v.y for v in f):+.3f})")
    print(f"z{z0:.2f} | " + " | ".join(lin))
for i in range(0, 40):
    y0 = ymin + i * 0.02; f = [v for v in vs if y0 <= v.y < y0 + 0.02 and abs(v.x) < 0.025]
    if f: print(f"y{y0:+.3f} z {min(v.z for v in f):.3f}..{max(v.z for v in f):.3f}")
