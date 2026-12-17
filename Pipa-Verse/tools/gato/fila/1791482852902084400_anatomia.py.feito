import bpy
g = bpy.data.objects["Gato"]; vs = [v.co.copy() for v in g.data.vertices]
ymin = min(v.y for v in vs); ymax = max(v.y for v in vs)
print("focinho y", round(ymin, 3), "ponta rabo y", round(ymax, 3), "base do rabo ~", round(ymin + 0.46, 3))
print("== pernas: centro (x,y) por altura, separando dianteira (y<0) e traseira (y>0) e lado")
for z0 in [i / 100 for i in range(0, 24, 2)]:
    lin = []
    for nome, cond in (("DE", lambda v: v.y < 0 and v.x > 0), ("DD", lambda v: v.y < 0 and v.x < 0), ("TE", lambda v: v.y > 0 and v.x > 0), ("TD", lambda v: v.y > 0 and v.x < 0)):
        f = [v for v in vs if z0 <= v.z < z0 + 0.01 and cond(v) and v.y < ymin + 0.46]
        if f: lin.append(f"{nome} x{sum(v.x for v in f)/len(f):+.3f} y{sum(v.y for v in f)/len(f):+.3f} ({min(v.y for v in f):+.3f}..{max(v.y for v in f):+.3f}) n{len(f)}")
    print(f"z{z0:.2f} | " + " | ".join(lin))
print("== corpo por y: z mín..máx (só |x|<0.03)")
for i in range(0, 34):
    y0 = ymin + i * 0.02; f = [v for v in vs if y0 <= v.y < y0 + 0.02 and abs(v.x) < 0.03]
    if f: print(f"y{y0:+.3f} z {min(v.z for v in f):.3f}..{max(v.z for v in f):.3f}")
