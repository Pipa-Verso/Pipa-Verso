import bpy
g = bpy.data.objects["Galinha"]; vs = [g.matrix_world @ v.co for v in g.data.vertices]
bico = min(vs, key=lambda v: v.y); print("ponta do bico", tuple(round(x,3) for x in bico))
topo = max(vs, key=lambda v: v.z); print("topo crista", tuple(round(x,3) for x in topo))
rabo = max(vs, key=lambda v: v.y); print("ponta do rabo", tuple(round(x,3) for x in rabo))
print("fatias em y (frente=-y): z min..max | x min..max | n")
for i in range(-24, 24, 2):
    y0 = i / 100; f = [v for v in vs if y0 <= v.y < y0 + 0.02 and v.z > 0.09]
    if f: print(f"y{y0:+.2f} z {min(v.z for v in f):.3f}..{max(v.z for v in f):.3f} x {min(v.x for v in f):+.3f}..{max(v.x for v in f):+.3f} n {len(f)}")
print("fatias em z (pernas, |x|>0.015): por perna y e x medios")
for i in range(0, 14):
    z0 = i / 100; 
    for lado, sinal in (("dir", 1), ("esq", -1)):
        f = [v for v in vs if z0 <= v.z < z0 + 0.01 and v.x * sinal > 0.012]
        if f: print(f"z{z0:.2f} {lado} n{len(f):4d} x {min(v.x for v in f):+.3f}..{max(v.x for v in f):+.3f} y {min(v.y for v in f):+.3f}..{max(v.y for v in f):+.3f}")
