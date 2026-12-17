import bpy
for c in bpy.data.collections: print(c.name, "oculta" if c.hide_viewport else "visível", len(c.all_objects))
g = bpy.data.objects["Capivara"]; vs = [v.co for v in g.data.vertices]
zmin = min(v.z for v in vs); print("z mín", round(zmin, 3), "z máx", round(max(v.z for v in vs), 3))
for z0 in [i / 100 for i in range(0, 20, 2)]:
    f = [v for v in vs if z0 <= v.z < z0 + 0.02]
    if f: print(f"z{z0:.2f} n{len(f)} y {min(v.y for v in f):.3f}..{max(v.y for v in f):.3f} x {min(v.x for v in f):.3f}..{max(v.x for v in f):.3f}")
