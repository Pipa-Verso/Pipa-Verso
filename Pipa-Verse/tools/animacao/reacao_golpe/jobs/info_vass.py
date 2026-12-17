import bpy
from mathutils import Vector
o = bpy.data.objects["vassoura"]
print("tipo", o.type, "pai", o.parent.name if o.parent else None, o.parent_bone, "dims", tuple(round(d, 3) for d in o.dimensions), "escala", tuple(round(x, 3) for x in o.scale))
print("filhos", [(c.name, c.type, tuple(round(d, 3) for d in c.dimensions)) for c in o.children_recursive][:6])
me = o.data if o.type == "MESH" else None
if me:
    import numpy as np
    a = np.array([v.co[:] for v in me.vertices]); print("bbox local min", a.min(0).round(3), "max", a.max(0).round(3), "nverts", len(a))
    # raio do cabo: vértices no meio do comprimento
    ax = int(np.argmax(a.max(0) - a.min(0))); mid = (a.max(0)[ax] + a.min(0)[ax]) / 2
    import numpy as _n; _ord=_n.argsort(_n.abs(a[:, ax]-mid)); sel = a[_ord[:16]]; print('perto do meio, ax:', sel[:, ax].round(3)[:8]); oth = [i for i in range(3) if i != ax]
    c = sel[:, oth].mean(0); r = np.linalg.norm(sel[:, oth] - c, axis=1); print("eixo", ax, "raio cabo (local)", r.max().round(4), "centro", c.round(3))
    lo = a[a[:, ax] < a.min(0)[ax] + 0.2 * (a.max(0)[ax] - a.min(0)[ax])]; hi = a[a[:, ax] > a.max(0)[ax] - 0.2 * (a.max(0)[ax] - a.min(0)[ax])]; print('ponta alta: extensao', (hi.max(0) - hi.min(0)).round(3)); print("ponta baixa: extensão", (lo.max(0) - lo.min(0)).round(3))
print("ação", o.animation_data.action.name if o.animation_data and o.animation_data.action else None, "hide", o.hide_viewport, o.hide_get())
