# Chevette (Fairheaven): volante e coluna de direção 6 cm para a frente e 5 cm para cima (referencial da raiz: frente +Y).
# Motivo: o volante deste modelo fica 15 cm à frente do quadril (aprovado: 30 cm) e encostava nas coxas do motorista;
# a ponta de baixo da coluna ficava em cima do pedal do freio. Vale nos dois arquivos (carros_novos e motorista).
import bpy, bmesh
from mathutils import Vector, Matrix
CARRO = "Chevette"; D = Vector((0, 0.06, 0.05))
raiz = bpy.data.objects["Veiculo_" + CARRO]
if raiz.get("volante_ajustado"):
    print("já ajustado")
else:
    R = raiz.matrix_world; Ri = R.inverted()
    vol = bpy.data.objects[CARRO + "_Volante"]
    vol.matrix_world = R @ Matrix.Translation(D) @ Ri @ vol.matrix_world
    # coluna: ilhas do Interior_Trim dentro da caixa medida (x -0,40..-0,34, y 0,48..0,91, z 0,40..0,70)
    n = 0
    for o in raiz.children_recursive:
        if o.type != "MESH" or "interior_trim" not in o.name.lower(): continue
        M = Ri @ o.matrix_world; Mi = M.inverted()
        bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); vis = set()
        for v in bm.verts:
            if v.index in vis: continue
            s, p = [], [v]; vis.add(v.index)
            while p:
                a = p.pop(); s.append(a)
                for e in a.link_edges:
                    b = e.other_vert(a)
                    if b.index not in vis: vis.add(b.index); p.append(b)
            cs = [M @ a.co for a in s]
            if all(-0.40 < c.x < -0.34 and 0.47 < c.y < 0.92 and 0.40 < c.z < 0.70 for c in cs):
                for a in s: a.co = Mi @ ((M @ a.co) + D)
                n += len(s)
        bm.to_mesh(o.data); o.data.update(); bm.free()
    raiz["volante_ajustado"] = True
    print("volante e coluna deslocados; vértices da coluna:", n)
bpy.ops.wm.save_mainfile()
