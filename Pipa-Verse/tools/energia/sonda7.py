import bpy
from mathutils import Vector
sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get()
for x, y in ((-47.5, 4.5), (-72.4, -6.8), (-19.2, 46.5), (-5.1, 46.6)):
    o = Vector((x, y, 300)); hs = []
    for _ in range(12):
        ok, loc, n, i, ob, mw = sc.ray_cast(dg, o, Vector((0, 0, -1)))
        if not ok: break
        r = ob
        while r.parent: r = r.parent
        hs.append((ob.name, r.name, round(loc.z, 2))); o = loc - Vector((0, 0, 0.01))
    print((x, y), hs)
import json
c = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\ln_postes_luz.json"))
print("postes de luz com z<0.5 perto da Rua_Media:", [[round(v,1) for v in p] for p in c if p[0] < -40 and -20 < p[1] < 20])
