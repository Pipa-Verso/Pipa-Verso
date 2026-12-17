# Conferidor do andar do gato: malha das 4 patas (contato, penetração, escorregamento), tremor, cotovelo para trás / joelho para frente.
import bpy, math
arm = bpy.data.objects[globals().get("ARM", "Capivara_rig")]; g = bpy.data.objects[globals().get("OBJ", "Capivara")]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "cap_andar"); ac = bpy.data.actions[ACAO]; arm.animation_data.action = ac; T = int(ac.frame_end) + 1
V = globals().get("V", 0.22 / 20)
PATAS = {"FE": "dedosf.E", "FD": "dedosf.D", "TE": "dedost.E", "TD": "dedost.D"}
dom = {v.index: g.vertex_groups[max(v.groups, key=lambda x: x.weight).group].name for v in g.data.vertices if v.groups}
idx = {k: [i for i, d in dom.items() if d == n] for k, n in PATAS.items()}
dados = []
for f in range(T + 1):
    sc.frame_set(f % T); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh()
    P = {k: [g.matrix_world @ me.vertices[i].co for i in ii] for k, ii in idx.items()}
    rot = {pb.name: (arm.matrix_world @ pb.matrix).to_quaternion() for pb in arm.pose.bones}
    PB = arm.pose.bones
    cot = {l: (PB[f"antebraco.{l}"].head - PB[f"braco.{l}"].head).normalized().y for l in "ED"}   # cotovelo atrás do ombro: >0
    joe = {l: (PB[f"perna.{l}"].head - (PB[f"coxa.{l}"].head + PB[f"perna.{l}"].tail) / 2).normalized().y for l in "ED"}   # joelho à frente da linha quadril–jarrete: <0
    dados.append((P, rot, cot, joe)); g.evaluated_get(dg).to_mesh_clear()
pen = 0; esc = 0
for k in PATAS:
    linha = []
    for f in range(T):
        A, B2 = dados[f][0][k], dados[f + 1][0][k]; zmin = min(p.z for p in A); pen = min(pen, zmin)
        baixos = [i for i, p in enumerate(A) if p.z < 0.004 and B2[i].z < 0.004]
        if baixos:
            dy = sum(B2[i].y - A[i].y for i in baixos) / len(baixos); esc = max(esc, abs(dy - V)); linha.append(f"{f}:{zmin*1000:+.1f}/{(dy - V)*1000:+.2f}")
        else: linha.append(f"{f}:ar{zmin*1000:.0f}")
    print(k, " ".join(linha))
pior = (0, "", 0)
for n in dados[0][1]:
    for f in range(T):
        a, b, c = dados[(f - 1) % T][1][n], dados[f][1][n], dados[(f + 1) % T][1][n]
        d = ((a.inverted() @ b).inverted() @ (b.inverted() @ c)).angle; d = math.degrees(min(d, 2 * math.pi - d))
        if d > pior[0]: pior = (d, n, f)
print("pior aceleração angular %.1f°/q² em %s q%d" % pior)
print("cotovelo para frente em:", [(f, l) for f in range(T) for l in "ED" if dados[f][2][l] < -0.05] or "nenhum", "| joelho para trás em:", [(f, l) for f in range(T) for l in "ED" if dados[f][3][l] > 0.05] or "nenhum")
print(f"RESUMO: penetração máx {pen*1000:.1f} mm; escorregamento máx {esc*1000:.2f} mm/q (velocidade {V*24:.3f} m/s)")
