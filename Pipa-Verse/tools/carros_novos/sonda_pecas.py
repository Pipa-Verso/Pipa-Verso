# ilhas do interior perto dos pés do motorista e do console (referencial da raiz: frente +Y, motorista em -X)
import bpy, bmesh
from mathutils import Vector
NOMES = globals().get("NOMES", ["Chevette"])
for nome in NOMES:
    raiz = bpy.data.objects["Veiculo_" + nome]; Ri = raiz.matrix_world.inverted()
    v = bpy.data.objects[nome + "_Volante"]
    lc = Ri @ (sum((v.matrix_world @ p.co for p in v.data.vertices), Vector()) / len(v.data.vertices))
    print("==", nome, "volante", tuple(round(x, 3) for x in lc))
    for o in raiz.children_recursive:
        if o.type != "MESH" or "interior" not in o.name.lower(): continue
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(Ri @ o.matrix_world); bm.verts.ensure_lookup_table(); vis = set()
        for vv in bm.verts:
            if vv.index in vis: continue
            s, p = [], [vv]; vis.add(vv.index)
            while p:
                a = p.pop(); s.append(a)
                for e in a.link_edges:
                    b = e.other_vert(a)
                    if b.index not in vis: vis.add(b.index); p.append(b)
            cs = [a.co for a in s]
            mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
            c = (mn + mx) / 2; t = mx - mn
            pes = (lc.x - 0.4 < c.x < lc.x + 0.3) and (lc.y + 0.15 < c.y < lc.y + 0.9) and (0.1 < c.z < lc.z - 0.1) and max(t) < 0.35
            cons = (lc.x + 0.15 < c.x < lc.x + 0.6) and (lc.y - 0.5 < c.y < lc.y + 0.5) and (0.25 < c.z < lc.z + 0.1) and max(t) < 0.4 and t.z > 0.03
            if pes or cons:
                print(f"  {'PE ' if pes else 'CON'} {o.name[:20]:20s} c=({c.x:+.3f},{c.y:+.3f},{c.z:.3f}) t=({t.x:.3f},{t.y:.3f},{t.z:.3f}) v={len(s)}")
        bm.free()
