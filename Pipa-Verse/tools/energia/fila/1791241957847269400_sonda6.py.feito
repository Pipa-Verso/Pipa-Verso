import bpy
from mathutils import Vector
o = bpy.data.objects["Predio_B1"]; print("pai de Predio_B1:", o.parent)
b1 = bpy.data.objects["B1_Corpo"]; print("pai B1_Corpo:", b1.parent.name if b1.parent else None)
col = bpy.data.collections["Energia_LajeNova"]
ps = sorted([x for x in col.objects if x.name.startswith("PosteEnergia")], key=lambda x: x.name)
sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get()
def raiz(ob):
    while ob.parent: ob = ob.parent
    return ob
for a, b in zip(ps, ps[1:]):
    A = a.matrix_world.translation + Vector((0, 0, 7.4)); B = b.matrix_world.translation + Vector((0, 0, 7.4))
    d = B - A; L = d.length
    if L > 45: continue
    ok, loc, n, i, ob, mw = sc.ray_cast(dg, A, d.normalized(), distance=L)
    print(a.name, b.name, round(L, 1), "bate:", ob.name if ok else None, raiz(ob).name if ok else "", round((loc - A).length, 1) if ok else "")
