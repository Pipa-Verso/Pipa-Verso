# Conferidor de ações paradas (bicar, parada): pés plantados (malha), bico (malha) nos quadros de contato, tremor.
import bpy, math
arm = bpy.data.objects["Galinha_rig"]; g = bpy.data.objects["Galinha"]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "bicar"); ac = bpy.data.actions[ACAO]; arm.animation_data.action = ac; T = int(ac.frame_end)
CONT = globals().get("CONT", [12, 16, 20, 24])
grp = lambda nomes: [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name in nomes and x.weight > 0.5]
pes = {l: [i for i in grp((f"dedos.{l}",)) if g.data.vertices[i].co.z < 0.008] for l in "ED"}; cab = grp(("cabeca",))   # pés: só a sola
dados = []
for f in range(T + 1):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    P = {k: [g.matrix_world @ me.vertices[i].co for i in idx] for k, idx in (("E", pes["E"]), ("D", pes["D"]), ("C", cab))}
    dados.append((P, {pb.name: (arm.matrix_world @ pb.matrix).to_quaternion() for pb in arm.pose.bones})); g.evaluated_get(dg).to_mesh_clear()
for l in "ED":
    mv = max(max((a - b).length for a, b in zip(dados[f][0][l], dados[0][0][l])) for f in range(T + 1))
    zmin = min(min(p.z for p in dados[f][0][l]) for f in range(T + 1))
    print(f"pé {l}: maior deslocamento de vértice {mv*1000:.2f} mm, mais baixo {zmin*1000:+.1f} mm")
for f in range(T + 1):
    zc = min(p.z for p in dados[f][0]["C"])
    if f in CONT or zc < 0.02: print(f"q{f:2d} bico (malha) mais baixo {zc*1000:+.1f} mm" + ("  <- contato" if f in CONT else ""))
pior = (0, "", 0)
for n in dados[0][1]:
    for f in range(1, T):
        a, b, c = dados[f-1][1][n], dados[f][1][n], dados[f+1][1][n]; d = ((a.inverted()@b).inverted() @ (b.inverted()@c)).angle; d = math.degrees(min(d, 2*math.pi-d))
        if d > pior[0]: pior = (d, n, f)
print("pior aceleração angular %.1f graus/quadro² em %s no quadro %d" % pior)
