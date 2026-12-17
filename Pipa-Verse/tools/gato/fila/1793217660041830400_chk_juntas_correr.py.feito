# Juntas do gato no correr: lado da dobra (cotovelo para trás, joelho para frente, jarrete e punho para trás) e ângulos internos.
import bpy, math
arm = bpy.data.objects["Gato_rig"]; sc = bpy.context.scene
ACAO = globals().get("ACAO", "correr"); ac = bpy.data.actions[ACAO]; arm.animation_data.action = ac; T = int(ac.frame_end) + 1
PB = arm.pose.bones
def lado_dobra(a, m, b):   # + = junta do meio atrás (+Y) da reta a->b
    ab = (b - a); t = (m - a).dot(ab) / ab.length_squared; return (m - (a + ab * t)).y
def ang(a, m, b): return math.degrees((a - m).angle(b - m))
ruins = []; amp = {}
for f in range(T):
    sc.frame_set(f); bpy.context.view_layer.update()
    for l in "ED":
        om, cot, pu, bo = PB[f"braco.{l}"].head, PB[f"antebraco.{l}"].head, PB[f"mao.{l}"].head, PB[f"dedosf.{l}"].head
        qu, jo, ja, bt = PB[f"coxa.{l}"].head, PB[f"perna.{l}"].head, PB[f"canela.{l}"].head, PB[f"dedost.{l}"].head
        for nome, v, sinal in (("cotovelo", lado_dobra(om, cot, pu), +1), ("joelho", lado_dobra(qu, jo, ja), -1), ("jarrete", lado_dobra(jo, ja, bt), +1)):
            if v * sinal < -0.002: ruins.append((f, l, nome, round(v * 1000, 1)))
        for nome, a in (("cotovelo", ang(om, cot, pu)), ("punho", ang(cot, pu, bo)), ("joelho", ang(qu, jo, ja)), ("jarrete", ang(jo, ja, bt))):
            lo, hi = amp.get(nome, (999, 0)); amp[nome] = (min(lo, a), max(hi, a))
print("dobra do lado errado:", ruins or "nenhuma")
print("ângulos internos (mín–máx):", {k: (round(a), round(b)) for k, (a, b) in amp.items()})
