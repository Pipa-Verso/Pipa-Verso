SO_TESTE = True; FT = 0
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_encarar.py", encoding="utf-8").read())
from mathutils.kdtree import KDTree
from mathutils import Vector as V
o = bpy.data.objects["Object_308"]
def pos():
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg)
    return [e.matrix_world @ v.co for v in e.data.vertices]
neutro(); p0 = pos()
cj = MW @ P["Jaw_M_042"].head; x0 = cj.x
kd = KDTree(len(p0))
for i, p in enumerate(p0): kd.insert(p, i)
kd.balance()
par = []
for i, p in enumerate(p0):
    if p.x > x0 + 0.004 and (p - cj).length < 0.16:
        q, j, d = kd.find(V((2 * x0 - p.x, p.y, p.z)))
        if d < 0.003: par.append((i, j))
print("x0", round(x0, 4), "pares", len(par))
def assim(p):
    ds = sorted((((p[i] - V((2 * x0 - p[j].x, p[j].y, p[j].z))).length), i) for i, j in par)
    return sum(d for d, _ in ds) / len(ds) * 1000, ds[-1][0] * 1000, p0[ds[-1][1]]
print("neutro assim", assim(p0)[:2])
for f in (28, 45, 60, 85, 120):
    montar(f); p = pos(); a = assim(p)
    # boca: vértice mais baixo do queixo vs neutro
    print(f"q{f} assim media {a[0]:.1f} max {a[1]:.1f} mm em {tuple(round(x,3) for x in a[2])}")
