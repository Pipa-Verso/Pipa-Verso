import bpy, itertools
SO_POSE = True
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\cavar_tatu.py", encoding="utf-8").read()
exec(src.split("if globals().get(\"SO_POSE\")")[0])
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\barriga_lib.py", encoding="utf-8").read().split("def medir")[0])
arm.animation_data.action = None
def vermelhos():
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = [0.0] * len(g.data.vertices)
    for e in g.data.edges:
        a, b = e.vertices; l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0; dv = max(0.0, (r - 1.0) / 0.5, (1.0 - r) / 0.4)
        pior[a] = max(pior[a], dv); pior[b] = max(pior[b], dv)
    zf = min(me.vertices[i].co.z for i in range(len(me.vertices)) if g.data.vertices[i].co.y < -0.38)
    g.evaluated_get(dg).to_mesh_clear(); return sum(1 for d in pior if d > 0.5), zf
res = []
for t_, n_, h_, cur in itertools.product((4, 8, 12), (0, 4), (0, 6, 12), (0.015, 0.025)):
    PRM.update(t=t_, n=n_, h=h_, cur=cur); vs = []
    for uE, uD in ((0.2, 0.7), (0.6, 0.1), (0.95, 0.45)):
        pose(1.0, uE, uD); v, zf = vermelhos(); vs.append(v)
    res.append((max(vs), t_, n_, h_, cur, round(zf * 1000)))
res.sort()
for r in res[:8]: print("vermelhos máx %d | tórax %d pescoço %d cabeça %d curso %.3f | focinho %d mm" % r)
for r in [x for x in res if x[1] == 0 and x[2] == 0 and x[3] == 0][:1]: print("ref", r)
