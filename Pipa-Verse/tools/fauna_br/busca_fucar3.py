import bpy, itertools
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fucar_quati.py", encoding="utf-8").read()
exec(src.split("KI = 1.0;")[0])
arm.animation_data.action = None; res = []
def vermelhos():
    dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = [0.0] * len(g.data.vertices)
    for e in g.data.edges:
        a, b = e.vertices; l0 = (g.data.vertices[a].co - g.data.vertices[b].co).length
        if l0 < 1e-6: continue
        r = (me.vertices[a].co - me.vertices[b].co).length / l0; dv = max(0.0, (r - 1.0) / 0.5, (1.0 - r) / 0.4)
        pior[a] = max(pior[a], dv); pior[b] = max(pior[b], dv)
    g.evaluated_get(dg).to_mesh_clear(); return sum(1 for d in pior if d > 0.5)
for l_, t_, n_, h_ in itertools.product((6, 12), (16, 24, 32), (-30, -40, -50), (-55, -65, -75)):
    PRM.update(l=l_, t=t_, n=n_, h=h_)
    for lado in (0, 14):
        pose(1.0, 1.0, lado=lado)
        if lado == 0: bz = boca_z(); v0 = vermelhos()
        else: v1 = vermelhos()
    if bz <= 0.025: res.append((v0 + v1, round(bz * 1000), l_, t_, n_, h_, v0, v1))
res.sort()
for r in res[:8]: print("vermelhos %d | focinho %d mm | lombar %d tórax %d pescoço %d cabeça %d | parado %d, de lado %d" % r)
