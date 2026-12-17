import bpy, bmesh
from mathutils import Vector
R = bpy.data.objects["Veiculo_Onibus"].matrix_world.inverted()
o = bpy.data.objects["poltrona_0"]; M = o.matrix_world
bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); vis = set()
for f in bm.faces:
    if f.index in vis: continue
    pilha = [f]; vis.add(f.index); fs = []
    while pilha:
        a = pilha.pop(); fs.append(a)
        for e in a.edges:
            for b in e.link_faces:
                if b.index not in vis: vis.add(b.index); pilha.append(b)
    ps = [R @ (M @ v.co) for v in {v for f in fs for v in f.verts}]
    a = Vector([min(p[k] for p in ps) for k in range(3)]); b = Vector([max(p[k] for p in ps) for k in range(3)])
    c = (a + b) / 2
    if c.x < -0.2 and c.y > 3.5: print(len(fs), "c", tuple(round(x, 3) for x in c), "t", tuple(round(x, 3) for x in b - a))
