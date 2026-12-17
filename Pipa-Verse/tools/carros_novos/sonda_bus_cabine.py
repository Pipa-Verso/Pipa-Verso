import bpy, bmesh
import numpy as np
from mathutils import Vector
raiz = bpy.data.objects["Veiculo_Onibus"]; Ri = raiz.matrix_world.inverted()
for o in raiz.children_recursive:
    if o.type != "MESH" or "_Roda_" in o.name: continue
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(Ri @ o.matrix_world); bm.verts.ensure_lookup_table(); vis = set()
    for v in bm.verts:
        if v.index in vis: continue
        s, p = [], [v]; vis.add(v.index)
        while p:
            a = p.pop(); s.append(a)
            for e in a.link_edges:
                b = e.other_vert(a)
                if b.index not in vis: vis.add(b.index); p.append(b)
        cs = np.array([tuple(a.co) for a in s]); mn = cs.min(0); mx = cs.max(0); c = (mn + mx) / 2; t = mx - mn
        if -1.15 < c[0] < -0.25 and 4.8 < c[1] < 5.7 and 1.1 < c[2] < 2.0 and max(t) < 0.7:
            anel = ""
            if len(s) >= 20:
                ci = cs.mean(0); _, S, Vt = np.linalg.svd(cs - ci); n = Vt[2]
                rp = np.linalg.norm((cs - ci) - np.outer((cs - ci) @ n, n), axis=1)
                if S[2] / max(S[0], 1e-6) < 0.25 and np.percentile(rp, 5) > 0.6 * rp.max(): anel = f" ANEL r={rp.max():.3f} n={np.round(n,2)}"
            print(f"{o.name[:16]:16s} {[m.name for m in o.data.materials][:1]} c=({c[0]:+.2f},{c[1]:+.2f},{c[2]:.2f}) t=({t[0]:.2f},{t[1]:.2f},{t[2]:.2f}) v={len(s)}{anel}")
    bm.free()
