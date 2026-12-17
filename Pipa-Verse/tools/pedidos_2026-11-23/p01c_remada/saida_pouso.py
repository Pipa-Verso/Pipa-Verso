# P01c 24/11/2026 — SAÍDA: o pé direito pousa JÁ NO LUGAR FINAL, sem arrastar no shape (pedido do coordenador, item a) e com a
# freada repartida em mais quadros, toda ANTES do contato (item b).
# Medido na versão das 10:19: o pé direito chega do laço (q25) a 98 mm/quadro no tornozelo e 114 na ponta, a 0,5 mm do shape;
# na saída ele ia 3 cm além do ponto de apoio e voltava encostado (q3–6), e depois ainda derivava 37 mm até o q10 porque o
# shape só passava a seguir o tornozelo direito no q10.
# O que este passo faz, só na perna direita dos quadros 1…C−1 de xl_remar_sai_v2 (C = quadro do pouso):
#   1. refaz a trilha do shape: tornozelo esquerdo até o q1, tornozelo direito do quadro C em diante (antes: do q10);
#   2. calcula a trajetória mais suave possível (mínimos quadrados da aceleração) do tornozelo e da ponta do pé, no plano do
#      shape, que continua a velocidade do laço (q24→q25) e chega PARADA no ponto de apoio A_R no quadro C;
#   3. o pé vai NO AR nesses quadros (ALT mm acima de onde estava, em arco) e só encosta no quadro C;
#   4. perna por IK de 2 ossos; o pé gira só em volta da normal do shape.
# Parâmetros (globals antes do exec): C (padrão 9), ALT (padrão 10.0 mm). Rodar depois de e2_exato.py e antes de
# limite_final.py e reparo.py. Não mexe no laço, na entrada nem no andar; o q0 da saída continua igual ao q25 do laço.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import numpy as np, json
PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/"
C = globals().get("C", 9); ALT = globals().get("ALT", 10.0) / 1000.0
ap = json.load(open(PASTA + "apoio.json")); A_L = Vector(ap["A_L"]); A_R = Vector(ap["A_R"])
Wi3 = W.inverted().to_3x3()
SAI = "xl_remar_sai_v2"; LACO = "xl_remar_v2"; NQ = 21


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
def _slot(o, a):
    o.animation_data.action = a
    if o.animation_data.action_slot is None and a.slots: o.animation_data.action_slot = a.slots[0]
def usar(ac): _slot(G, bpy.data.actions[ac]); _slot(SK, bpy.data.actions[ac + "_skate"])
def _cb(a): return a.layers[0].strips[0].channelbag(a.slots[0])
def _ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


# ---- 1. trilha do shape: tornozelo E até q1, tornozelo D do quadro C em diante, interpolado no meio (mesma regra do e2, com C no lugar de 10)
usar(SAI); s = bpy.data.actions[SAI + "_skate"]; loc = {}
for f in range(NQ):
    sc.frame_set(f); upd()
    r = ('LeftFoot', A_L) if f <= 1 else (('RightFoot', A_R) if f >= C else None)
    if r is None: continue
    d = rel(r[0]) - r[1]; l = SK.location.copy(); l.x += d.x; l.y += d.y; loc[f] = l
fs = sorted(loc)
for f in range(NQ):
    if f in loc: continue
    a_ = max(x for x in fs if x < f); b_ = min(x for x in fs if x > f); loc[f] = loc[a_].lerp(loc[b_], _ss((f - a_) / (b_ - a_)))
for f in range(NQ):
    sc.frame_set(f); SK.location = loc[f]; SK.keyframe_insert("location", frame=f)
for fc in _cb(s).fcurves:
    if fc.data_path == "location":
        for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
        fc.update()

# ---- 2. trajetórias
def ler(ac, qs):
    usar(ac); r = {}
    for f in qs:
        sc.frame_set(f); upd(); r[f] = (rel('RightFoot'), rel('RightToeBase'))
    return r
Lq = ler(LACO, range(0, 42)); Sq = ler(SAI, range(0, NQ))
print("salto q25 do laço × q0 da saída antes de mexer (mm):", round((Lq[25][0] - Sq[0][0]).length * 1000, 2), round((Lq[25][1] - Sq[0][1]).length * 1000, 2))
LIVRES = list(range(1, C)); FIXOS = list(range(C, min(C + 3, NQ)))
def resolver(i):
    antes = [Lq[23][i], Lq[24][i], Lq[25][i]]; depois = [Sq[f][i] for f in FIXOS]; n = len(LIVRES); sai = {f: Sq[f][i].copy() for f in LIVRES}
    for c in (0, 1):
        fx = [v[c] for v in antes] + [None] * n + [v[c] for v in depois]; A = []; b = []
        for k in range(1, len(fx) - 1):
            lin = [0.0] * n; cte = 0.0
            for j, co in ((k - 1, 1.0), (k, -2.0), (k + 1, 1.0)):
                if fx[j] is None: lin[j - 3] += co
                else: cte += co * fx[j]
            A.append(lin); b.append(-cte)
        x = np.linalg.lstsq(np.array(A), np.array(b), rcond=None)[0]
        for j, f in enumerate(LIVRES): sai[f][c] = float(x[j])
    cad = antes + [sai[f] for f in LIVRES] + depois
    ac = [(cad[k + 1] - 2 * cad[k] + cad[k - 1]).length * 100 for k in range(1, len(cad) - 1)]
    return sai, ac
alvo = {}
for i, nome in ((0, 'tornozelo'), (1, 'ponta')):
    alvo[i], ac = resolver(i)
    print(f"{nome}: aceleração prevista no plano, do q24 do laço em diante (cm/q²):", [round(v, 1) for v in ac], "| maior", round(max(ac), 1))
    print(f"   caminho (mm):", [(f, round(alvo[i][f].x * 1000), round(alvo[i][f].y * 1000)) for f in LIVRES])

# ---- 3 e 4. aplicar na perna direita, quadros 1…C−1 (no ar, em arco)
usar(SAI)
for f in LIVRES:
    sc.frame_set(f); upd(); R = T().to_3x3(); sA, sT = Sq[f]; nA, nT = alvo[0][f], alvo[1][f]
    t = f / float(C); sobe = ALT * 4.0 * t * (1.0 - t)                       # arco: 0 no q0 e no pouso
    m0 = P['RightFoot'].matrix.copy(); d = Vector((nA.x - sA.x, nA.y - sA.y, sobe))
    mover_tornozelo('Right', Wi3 @ (R @ d)); upd()
    a0 = math.atan2(sT.y - sA.y, sT.x - sA.x); a1 = math.atan2(nT.y - nA.y, nT.x - nA.x); ang = (a1 - a0 + math.pi) % (2 * math.pi) - math.pi
    eixo = (Wi3 @ (R @ Vector((0, 0, 1)))).normalized(); rot = Matrix.Rotation(ang, 3, eixo)
    m = (rot @ m0.to_3x3()).to_4x4(); m.translation = P['RightFoot'].matrix.translation; P['RightFoot'].matrix = m; upd()
    for b in ('RightUpLeg', 'RightLeg', 'RightFoot'): P[b].keyframe_insert("rotation_quaternion", frame=f)
    bm = bio.medir()
    print(f"q{f}: tornozelo {d.length * 1000:.0f} mm (sobe {sobe * 1000:.1f}), giro do pé {math.degrees(ang):.1f}° | tornozelo° {bm['Right_tornozelo']:.1f} | fora {bio.fora(bm)}")
sc.frame_set(0); upd()
print("salto q25 do laço × q0 da saída depois (mm):", round((Lq[25][0] - rel('RightFoot')).length * 1000, 2))
print("saida_pouso pronto | C =", C, "| ALT mm =", ALT * 1000)
