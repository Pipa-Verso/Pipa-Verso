# cabeça/rosto x vareta do meio (eixo x=0, z=-R, ao longo de y no espaço da pipa): negativo = dentro da vareta
import bpy, math
sc = bpy.context.scene; C = bpy.data.objects["Default"]; Rf = bpy.data.objects["unified-face"]; G = bpy.data.objects["Genies"]
ACAO, PIPA, QS = globals().get("ACAO", "planar_APROVADA"), globals().get("PIPA", "pipa_planar"), globals().get("QS", (0, 8, 15, 23, 30, 45))
G.animation_data.action = bpy.data.actions[ACAO]
K = bpy.data.objects[PIPA]
R = 0.016 * 1.3 / 2
nomes = {g.index: g.name for g in C.vertex_groups}
ids = [v.index for v in C.data.vertices if v.groups and "Hand" not in nomes[max(v.groups, key=lambda x: x.weight).group]]
for fr in QS:
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get(); inv = K.matrix_world.inverted()
    pts = []
    m = C.evaluated_get(dg).to_mesh(); pts += [(inv @ (C.matrix_world @ m.vertices[i].co), nomes[max(m.vertices[i].groups, key=lambda x: x.weight).group]) for i in ids]; C.evaluated_get(dg).to_mesh_clear()
    m = Rf.evaluated_get(dg).to_mesh(); pts += [(inv @ (Rf.matrix_world @ v.co), "rosto") for v in m.vertices]; Rf.evaluated_get(dg).to_mesh_clear()
    pior = (9, None, None)
    for p, n in pts:
        if -0.585 * 1.3 <= p.y <= 0.715 * 1.3:
            d = math.hypot(p.x, p.z + R) - R
            if d < pior[0]: pior = (d, n, p)
    print(fr, f"vareta do meio: {pior[0]*1000:.1f} mm de {pior[1]} (y {pior[2].y:.3f})")
