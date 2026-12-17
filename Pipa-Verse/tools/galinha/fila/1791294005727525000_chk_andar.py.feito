# Conferidor do "andar": contato da MALHA do pé, escorregamento no apoio (deve andar +v/quadro para trás), tremor, direção do joelho/dedos.
import bpy, math
from mathutils import Vector
arm = bpy.data.objects["Galinha_rig"]; g = bpy.data.objects["Galinha"]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "andar"); arm.animation_data.action = bpy.data.actions[ACAO]
ac = bpy.data.actions[ACAO]; T = int(ac.frame_end) + 1
V = globals().get("V", 0.12 / (0.60 * 18))   # velocidade do corpo = passada no apoio / tempo de apoio
idx = {l: [v.index for v in g.data.vertices for x in v.groups if g.vertex_groups[x.group].name in (f"dedos.{l}", f"canela.{l}") and x.weight > 0.5] for l in "ED"}
dg = bpy.context.evaluated_depsgraph_get(); dados = []
for f in range(T + 1):
    sc.frame_set(f % T if f < T else 0); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    me = g.evaluated_get(dg).to_mesh(); P = {l: [g.matrix_world @ me.vertices[i].co for i in idx[l]] for l in "ED"}
    rot = {pb.name: (arm.matrix_world @ pb.matrix).to_quaternion() for pb in arm.pose.bones}
    joelho = {l: (arm.pose.bones[f"perna.{l}"].head - arm.pose.bones[f"coxa.{l}"].head) for l in "ED"}
    dedo = {l: (arm.pose.bones[f"dedos.{l}"].tail - arm.pose.bones[f"dedos.{l}"].head) for l in "ED"}
    dados.append((P, rot, joelho, dedo)); g.evaluated_get(dg).to_mesh_clear()
pior_esc = 0; pior_pen = 0; pior_flut = 0
for l in "ED":
    for f in range(T):
        P0 = dados[f][0][l]; P1 = dados[f + 1][0][l]
        zmin = min(p.z for p in P0); pior_pen = min(pior_pen, zmin)
        baixos = [i for i, p in enumerate(P0) if p.z < 0.004]
        if baixos:   # apoio: vértices encostados no chão
            pior_flut = max(pior_flut, zmin) if zmin > 0 else pior_flut
            dy = sum(P1[i].y - P0[i].y for i in baixos) / len(baixos); dz = sum(P1[i].z - P0[i].z for i in baixos) / len(baixos)
            esc = abs(dy - V) if all(P1[i].z < 0.006 for i in baixos) else 0
            pior_esc = max(pior_esc, esc)
            print(f"{l} q{f:2d} apoio n{len(baixos):3d} zmin {zmin*1000:+.1f}mm  avanço {dy*1000:+.2f}mm (deve {V*1000:+.2f})  dz {dz*1000:+.2f}mm")
        else: print(f"{l} q{f:2d} no ar  zmin {zmin*1000:+.1f}mm")
# tremor: aceleração angular (graus/quadro²) de cada osso no mundo, ciclo fechado
pior_ac = (0, "")
for n in dados[0][1]:
    ang = []
    for f in range(T):
        a, b, c = dados[(f - 1) % T][1][n], dados[f][1][n], dados[(f + 1) % T][1][n]
        w1 = (a.inverted() @ b); w2 = (b.inverted() @ c)
        d = (w1.inverted() @ w2).angle; d = min(d, 2 * math.pi - d); ang.append(math.degrees(d))
    m = max(ang); pior_ac = max(pior_ac, (m, n))
print("pior aceleração angular", round(pior_ac[0], 2), "graus/quadro² em", pior_ac[1])
ruim_j = [(l, f) for f in range(T) for l in "ED" if dados[f][2][l].normalized().y > 0.05]   # joelho deve ir para -y (frente)
ruim_d = [(l, f) for f in range(T) for l in "ED" if dados[f][3][l].normalized().y > -0.2]
print("joelho para trás em", ruim_j or "nenhum quadro", "| dedos fora da frente em", ruim_d or "nenhum quadro")
print(f"RESUMO: penetração máx {pior_pen*1000:.1f} mm; escorregamento máx {pior_esc*1000:.2f} mm/quadro")
