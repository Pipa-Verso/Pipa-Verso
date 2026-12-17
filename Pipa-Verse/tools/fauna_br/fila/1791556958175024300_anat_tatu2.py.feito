import bpy
g = bpy.data.objects["Tatu"]; vs = [v.co.copy() for v in g.data.vertices]
for z0 in [i / 100 for i in range(0, 16, 1)]:
    lin = []
    for nome, cond in (("FE", lambda v: v.y < -0.20 and v.x > 0), ("FD", lambda v: v.y < -0.20 and v.x < 0), ("TE", lambda v: -0.20 < v.y < 0.0 and v.x > 0.015), ("TD", lambda v: -0.20 < v.y < 0.0 and v.x < -0.015)):
        f = [v for v in vs if z0 <= v.z < z0 + 0.01 and cond(v)]
        if f: lin.append(f"{nome} x{sum(v.x for v in f)/len(f):+.3f} y{sum(v.y for v in f)/len(f):+.3f} ({min(v.y for v in f):+.3f}..{max(v.y for v in f):+.3f}) xr {min(v.x for v in f):+.3f}..{max(v.x for v in f):+.3f}")
    print(f"z{z0:.2f} | " + " | ".join(lin))
cara = [v for v in vs if v.y < -0.30]; print("cabeça: z", round(min(v.z for v in cara),3), round(max(v.z for v in cara),3), "orelhas topo", round(max(v.z for v in vs if v.y < -0.25),3))
casco = [v for v in vs if -0.30 < v.y < 0.02]; print("casco largura x", round(min(v.x for v in casco),3), round(max(v.x for v in casco),3))
