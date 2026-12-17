# Completa o indice_basquete.json: por quadro, mão D/E na bola (centro da bola a ≤ raio+5 cm do meio da palma);
# no fim, deslocamento dos pés (meio das pontas) e giro do corpo (direção dos pés) em relação ao 1º quadro, eixo do Unity.
import bpy, json, math
from mathutils import Vector
p = "C:/re_skate/unity_stage/basquete/indice_basquete.json"; ind = json.load(open(p, encoding="utf-8"))
G = bpy.data.objects["Genies"]; BO = bpy.data.objects["BolaBasquete"]; sc = bpy.context.scene; P = G.pose.bones; W = G.matrix_world; Gi = W.inverted()
R = BO.dimensions.x / 2
def palma(l): return (W @ P[l + "Hand"].head + W @ P[l + "HandMiddle1"].head) / 2
def pes():
    a = Gi @ ((W @ P["LeftToeBase"].head + W @ P["RightToeBase"].head) / 2)
    d = (Gi @ (W @ P["LeftToeBase"].head)) - (Gi @ (W @ P["LeftFoot"].head)) + (Gi @ (W @ P["RightToeBase"].head)) - (Gi @ (W @ P["RightFoot"].head))
    return Vector((-a.x, -a.y)), math.degrees(math.atan2(-d.x, -d.y))     # Unity (x, z); yaw: 0 = frente (+Z), + = para a direita
for nome, a in ind["acoes"].items():
    act = bpy.data.actions["bq_" + nome + "_APROVADA"]; G.animation_data.action = act
    if G.animation_data.action_slot is None and len(act.slots): G.animation_data.action_slot = act.slots[0]
    ba = bpy.data.actions["bola_bq_" + nome + "_APROVADA"]; BO.animation_data.action = ba
    if BO.animation_data.action_slot is None and len(ba.slots): BO.animation_data.action_slot = ba.slots[0]
    cd, ce = [], []
    for f in range(a["quadros"]):
        sc.frame_set(f); b = BO.matrix_world.translation
        cd.append(1 if (palma("Right") - b).length < R + 0.05 else 0); ce.append(1 if (palma("Left") - b).length < R + 0.05 else 0)
        if f == 0: p0, y0 = pes()
    p1, y1 = pes()
    a["mao_d"] = "".join(map(str, cd)); a["mao_e"] = "".join(map(str, ce))
    a["fim_desloc"] = [round(p1.x - p0.x, 4), round(p1.y - p0.y, 4)]; a["fim_giro"] = round((y1 - y0 + 180) % 360 - 180, 2)
json.dump(ind, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
for n, a in ind["acoes"].items(): print(n, a["fim_desloc"], a["fim_giro"], "D", a["mao_d"], "E", a["mao_e"])
