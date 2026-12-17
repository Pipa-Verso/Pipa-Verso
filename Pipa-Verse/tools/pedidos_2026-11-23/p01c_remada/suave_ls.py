# P01c 24/11/2026 — emenda laço→saída sem tranco: no laço (q25) o pé direito passa sobre o shape a ~10 cm/quadro e na saída ele
# assenta; a parada era seca (aceleração na emenda maior que o pico do próprio laço). Aqui o tornozelo e a ponta do pé direito da
# saída (q1…q6) recebem a trajetória mais suave possível (mínimos quadrados da aceleração) que continua a velocidade do laço e
# chega na pose da saída no q7. Só no PLANO do shape (altura do tornozelo e inclinação do pé iguais: o contato sola×shape não muda);
# perna por IK de 2 ossos; pé gira só em volta da normal do shape. Rodar depois de e2_exato.py e antes de reparo.py.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import numpy as np
Wi3 = W.inverted().to_3x3()
def mover_tornozelo(l, delta):
    H = P[l + 'UpLeg'].head.copy(); K = P[l + 'Leg'].head.copy(); A = P[l + 'Foot'].head.copy(); A2 = A + delta
    L1 = (K - H).length; L2 = (A - K).length; u = (A - H).normalized(); u2 = A2 - H; d = min(u2.length, (L1 + L2) * 0.9995); u2.normalize()
    polo = (K - H) - u * (K - H).dot(u)
    if polo.length < 1e-5: return False
    polo = (u.rotation_difference(u2) @ polo).normalized()
    a = (L1 * L1 - L2 * L2 + d * d) / (2 * d); h = math.sqrt(max(0.0, L1 * L1 - a * a)); K2 = H + u2 * a + polo * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', K2 - H); girar_seg(P[l + 'Leg'], l + 'Foot', (H + u2 * d) - P[l + 'Leg'].head); return True
def T(): return SK.matrix_world @ M0.inverted()
def rel(o): return T().inverted() @ (W @ P[o].head)
def usar(ac): G.animation_data.action = bpy.data.actions[ac]; SK.animation_data.action = bpy.data.actions[ac + "_skate"]
def ler(ac, qs):
    usar(ac); r = {}
    for f in qs:
        sc.frame_set(f); upd(); r[f] = (rel('RightFoot'), rel('RightToeBase'))
    return r
LIVRES = list(range(1, 7)); NS = 10
Lq = ler("xl_remar_v2", range(0, 42)); Sq = ler("xl_remar_sai_v2", range(0, NS))
def pico(i): return max((Lq[f + 1][i] - 2 * Lq[f][i] + Lq[f - 1][i]).length for f in range(1, 39))
def resolver(i, lam):
    fixo = [Lq[23][i], Lq[24][i], Lq[25][i]]; s = [Sq[f][i] for f in range(NS)]; n = len(LIVRES); sai = [v.copy() for v in s]
    for c in (0, 1):
        seq = lambda x: [fixo[0][c], fixo[1][c], fixo[2][c]] + list(x) + [s[f][c] for f in range(LIVRES[-1] + 1, NS)]
        m = len(seq([0] * n)); A = []; b = []
        for k in range(1, m - 1):
            lin = [0.0] * n; cte = 0.0
            for j, co in ((k - 1, 1.0), (k, -2.0), (k + 1, 1.0)):
                if 3 <= j < 3 + n: lin[j - 3] += co
                else: cte += co * seq([0] * n)[j]
            A.append(lin); b.append(-cte)
        for j in range(n):
            lin = [0.0] * n; lin[j] = lam ** 0.5; A.append(lin); b.append(lam ** 0.5 * s[LIVRES[j]][c])
        x = np.linalg.lstsq(np.array(A), np.array(b), rcond=None)[0]
        for j, f in enumerate(LIVRES): sai[f][c] = float(x[j])
    cad = fixo + sai[1:]; ac = [(cad[k + 1] - 2 * cad[k] + cad[k - 1]).length for k in range(1, len(cad) - 1)]
    return sai, max(ac)
alvo = {}
for i, nome in ((0, 'tornozelo'), (1, 'ponta')):
    pk = pico(i); lam = 1.0; r = resolver(i, lam)
    while r[1] > 0.8 * pk and lam > 1e-4: lam *= 0.7; r = resolver(i, lam)
    alvo[i] = r[0]; print(f"{nome}: pico do laço {pk * 100:.1f} cm/q² | novo pico em volta da emenda {r[1] * 100:.1f} | peso {lam:.4f} | maior desvio da saída {max((r[0][f] - Sq[f][i]).length for f in LIVRES) * 1000:.0f} mm")
usar("xl_remar_sai_v2")
for f in LIVRES:
    sc.frame_set(f); upd(); R = T().to_3x3(); sA, sT = Sq[f]; nA, nT = alvo[0][f], alvo[1][f]
    m0 = P['RightFoot'].matrix.copy(); d = Vector((nA.x - sA.x, nA.y - sA.y, 0.0))
    mover_tornozelo('Right', Wi3 @ (R @ d)); upd()
    a0 = math.atan2(sT.y - sA.y, sT.x - sA.x); a1 = math.atan2(nT.y - nA.y, nT.x - nA.x); ang = (a1 - a0 + math.pi) % (2 * math.pi) - math.pi
    eixo = (Wi3 @ (R @ Vector((0, 0, 1)))).normalized(); rot = Matrix.Rotation(ang, 3, eixo)
    m = (rot @ m0.to_3x3()).to_4x4(); m.translation = P['RightFoot'].matrix.translation; P['RightFoot'].matrix = m; upd()
    for b in ('RightUpLeg', 'RightLeg', 'RightFoot'): P[b].keyframe_insert("rotation_quaternion", frame=f)
    print(f"q{f}: tornozelo {d.length * 1000:.0f} mm, giro do pé {math.degrees(ang):.1f}° → tornozelo {[round(c * 1000) for c in rel('RightFoot')]} ponta {[round(c * 1000) for c in rel('RightToeBase')]}")
print("suave_ls pronto")
