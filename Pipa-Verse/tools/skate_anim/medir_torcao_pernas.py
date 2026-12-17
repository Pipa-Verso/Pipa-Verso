# 18/10/2026 — Torção das pernas (só lê): giro em volta do eixo do osso entre vizinhos, em todos os quadros. A pele da canela/coxa
# está nos *TwistBind; se eles ficam parados, todo o giro concentra no tornozelo/joelho/virilha (malha torcida).
import bpy, math
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
def tor(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    wa = G.pose.bones[a].matrix.to_3x3().normalized(); wb = G.pose.bones[b].matrix.to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180
PARES = lambda l: ((l + "LegTwist3Bind", l + "FootBind", "torn"), ("Hips", l + "UpLegTwist1Bind", "virilha"), (l + "UpLegTwist3Bind", l + "Leg", "joelho"))
for b in ("LeftUpLegTwist1Bind", "LeftUpLegTwist2Bind", "LeftUpLegTwist3Bind", "LeftLegTwist1Bind", "LeftLegTwist2Bind", "LeftLegTwist3Bind"):
    bb = G.data.bones[b]; pai = bb.parent; L = (pai.tail_local - pai.head_local).length
    print("posição", b, round((bb.head_local - pai.head_local).length / L, 2))
for acao in ACOES_T:
    a = bpy.data.actions[acao]; G.animation_data.action = a; n = int(a.frame_range[1]) + 1; pior = {}
    for f in range(n):
        sc.frame_set(f)
        for l in ("Left", "Right"):
            for x, y, k in PARES(l):
                t = abs(tor(x, y)); kk = l[0] + k
                if t > pior.get(kk, (0, 0))[0]: pior[kk] = (round(t), f)
    print("TOR", acao, pior)
