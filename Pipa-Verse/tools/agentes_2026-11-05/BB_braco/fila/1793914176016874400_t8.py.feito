ETAPA = "nada"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/pegar_cima.py", encoding="utf-8").read())
p = PRM; K = chaves(p)
from collections import Counter
def quem(Mf):
    dg = bpy.context.evaluated_depsgraph_get(); inv = Mf.inverted(); c = Counter()
    for o in AVM:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); Mw = o.matrix_world; d = _dono(o); loc = {}
        for v in me.vertices:
            if d[v.index].startswith(M_ + "Hand"): loc[v.index] = inv @ (Mw @ v.co)
        for e in me.edges:
            a, b = e.vertices
            if a in loc and b in loc:
                pa, pb_ = loc[a], loc[b]
                if (pa.z > 0) != (pb_.z > 0):
                    t = pa.z / (pa.z - pb_.z); x = pa.x + (pb_.x - pa.x) * t; y = pa.y + (pb_.y - pa.y) * t
                    if abs(x) <= W / 2 and abs(y) <= H / 2: c[d[a]] += 1; c["xy %.3f %.3f" % (x, y)] += 0
        ev.to_mesh_clear()
    return c
for f in (44, 46, 50, 56, 62, 70, 75):
    Mf, err = montar(f, p, K); print(f, dict(quem(Mf)) and {k: v for k, v in quem(Mf).items() if v}, flush=True)
