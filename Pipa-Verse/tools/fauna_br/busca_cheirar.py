import bpy, itertools
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\cheirar_gamba.py", encoding="utf-8").read()
exec(src.split("KI = 1.0;")[0])
arm.animation_data.action = None
E = [(e.vertices[0], e.vertices[1], (g.data.vertices[e.vertices[0]].co - g.data.vertices[e.vertices[1]].co).length) for e in g.data.edges]
def ruins():
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    n = sum(1 for a, b, l0 in E if l0 > 1e-6 and not (0.6 <= (me.vertices[a].co - me.vertices[b].co).length / l0 <= 1.5)); g.evaluated_get(dg).to_mesh_clear(); return n
res = []
for l_, t_, n_, h_ in itertools.product((0, 8), (12, 20, 28), (-35, -50, -65), (-60, -75, -90)):
    PRM.update(l=l_, t=t_, n=n_, h=h_); pose(1.0, 1.0); bz = boca_z(); r0 = ruins(); pose(1.0, 1.0, lado=14); r1 = ruins()
    res.append((max(r0, r1), round(bz * 1000), l_, t_, n_, h_))
res = sorted(res, key=lambda r: (r[1] > 30, r[0]))
for r in res[:6]: print("ruins %d | focinho %d mm | lombar %d tórax %d pescoço %d cabeça %d" % r)
