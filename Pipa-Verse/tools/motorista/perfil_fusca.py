import bpy
from mathutils import Vector
sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get()
bpy.data.objects["Genies"].hide_set(True); bpy.data.objects["Default"].hide_set(True); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
X = 0.30
print("raio para baixo de z=1.25, lado do motorista x=%.2f" % X)
for k in range(-14, 12):
    y = k * 0.05; o = Vector((X, y, 1.25)); hs = []
    for _ in range(3):
        ok, loc, n, i, ob, mw = sc.ray_cast(dg, o, Vector((0, 0, -1)))
        if not ok: break
        hs.append(f"{ob.name[2:12]}@{loc.z:.2f}"); o = loc - Vector((0, 0, 0.005))
    print(f" y={y:+.2f}", hs)
print("raios para trás (+y) a partir de y=-0.3 em várias alturas (encosto)")
for z in (0.55, 0.65, 0.75, 0.85, 0.95, 1.05):
    ok, loc, n, i, ob, mw = sc.ray_cast(dg, Vector((X, -0.3, z)), Vector((0, 1, 0)))
    print(f" z={z:.2f}", ob.name[2:12] if ok else None, round(loc.y, 3) if ok else None)
print("raios para a frente (-y) junto ao assoalho (pedais)")
for z in (0.20, 0.25, 0.30, 0.35, 0.40):
    for x in (0.15, 0.28, 0.40):
        ok, loc, n, i, ob, mw = sc.ray_cast(dg, Vector((x, -0.5, z)), Vector((0, -1, 0)))
        print(f" x={x:.2f} z={z:.2f}", ob.name[2:12] if ok else None, round(loc.y, 3) if ok else None)
bpy.data.objects["Genies"].hide_set(False); bpy.data.objects["Default"].hide_set(False)
