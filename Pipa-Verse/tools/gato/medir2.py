import bpy
g = bpy.data.objects["Gato"]; vs = [v.co for v in g.data.vertices]
zmin = min(v.z for v in vs); ymin = min(v.y for v in vs); ymax = max(v.y for v in vs)
print("z mín (chão)", round(zmin, 1), "y", round(ymin, 1), round(ymax, 1))
for i in range(0, 42):
    y0 = ymin + i * 20; f = [v for v in vs if y0 <= v.y < y0 + 20]
    if f: print(f"y{y0 - ymin:5.0f} n{len(f):4d} z {min(v.z for v in f) - zmin:6.0f}..{max(v.z for v in f) - zmin:6.0f} larg x {max(v.x for v in f) - min(v.x for v in f):5.0f}")
