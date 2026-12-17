SO_TESTE = True; FT = 0
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_encarar.py", encoding="utf-8").read())
from mathutils.kdtree import KDTree
from mathutils import Vector as V
o = bpy.data.objects["Object_308"]
b = [o.matrix_world @ v.co for v in o.data.vertices]
cjb = arm.matrix_world @ P["Jaw_M_042"].bone.head_local; xb = cjb.x
kd = KDTree(len(b))
for i, p in enumerate(b): kd.insert(p, i)
kd.balance()
par = []
for i, p in enumerate(b):
    if p.x > xb + 0.003 and (p - cjb).length < 0.16:
        q, j, d = kd.find(V((2 * xb - p.x, p.y, p.z)))
        if d < 0.002: par.append((i, j))
def pos():
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg)
    return [e.matrix_world @ v.co for v in e.data.vertices]
def assim(p):
    # plano de simetria atual: média dos pares
    x0 = sum(p[i].x + p[j].x for i, j in par) / (2 * len(par))
    ds = sorted(((p[i] - V((2 * x0 - p[j].x, p[j].y, p[j].z))).length, i) for i, j in par)
    return sum(d for d, _ in ds) / len(ds) * 1000, ds[-1][0] * 1000, b[ds[-1][1]]
print("pares", len(par))
for f in (0, 28, 45, 60, 85, 120):
    montar(f); a = assim(pos()); print(f"q{f} assim media {a[0]:.1f} max {a[1]:.1f} mm em {tuple(round(x,3) for x in a[2])}")
