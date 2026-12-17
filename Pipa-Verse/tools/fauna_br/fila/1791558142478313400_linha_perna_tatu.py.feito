# Linha central real das pernas (só ilha do corpo, perto de cada perna) por altura.
import bpy
g = bpy.data.objects["Tatu"]; vs = [v.co for v in g.data.vertices]
for z0 in [i / 100 for i in range(0, 13)]:
    lin = []
    for nome, (ya, yb) in (("T", (-0.16, -0.02)), ("F", (-0.34, -0.22))):
        f = [v for v in vs if z0 <= v.z < z0 + 0.01 and ya < v.y < yb and 0.015 < v.x < 0.07]
        if f: lin.append(f"{nome} y{sum(v.y for v in f)/len(f):+.3f} x{sum(v.x for v in f)/len(f):+.3f} n{len(f)}")
    print(f"z{z0:.2f} " + " | ".join(lin))
