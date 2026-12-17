# Mede a torção entre pedaços vizinhos do braço (graus, em torno do eixo do osso) em todos os quadros de ACOES (global).
import bpy, math
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.use_nla = False
def tor(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    wa = (G.matrix_world @ G.pose.bones[a].matrix).to_3x3().normalized(); wb = (G.matrix_world @ G.pose.bones[b].matrix).to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); t = (t + 180) % 360 - 180; return t
for acao in globals()["ACOES"]:
    G.animation_data.action = bpy.data.actions[acao]; n = int(bpy.data.actions[acao].frame_range[1]) + 1
    pior = {}
    for fr in range(n):
        sc.frame_set(fr)
        for l in ("Left", "Right"):
            for a, b in ((l + "ArmTwist3Bind", l + "ForeArmTwist1Bind"), (l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind"),
                         (l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"), (l + "ForeArmTwist3Bind", l + "Hand")):
                t = abs(tor(a, b)); k = l[0] + ":" + a.replace(l, "")[:-4] + ">" + b.replace(l, "").replace("Bind", "")
                if t > pior.get(k, (0, 0))[0]: pior[k] = (round(t), fr)
    print(acao, "| pior torção por junta (graus, quadro):", pior)
