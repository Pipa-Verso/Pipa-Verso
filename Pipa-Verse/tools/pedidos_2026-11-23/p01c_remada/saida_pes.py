# P01c 24/11/2026 — SAÍDA (xl_remar_sai_v2): pés sem arrasto, freada do pé direito toda no ar. Substitui o saida_pouso.py.
# Regra (decisão do coordenador de 24/11: pouso no q9, zero arrasto depois do contato, sem refazer a coreografia):
#   • q0 = q25 do laço (não é tocado). Enquanto o pé direito freia NO AR (q1…C−1), o apoio é o pé ESQUERDO: o shape segue a
#     BOLA do pé esquerdo (junta da ponta: o calcanhar está alto, o pé gira sobre a bola) → bola do pé esquerdo não escorrega.
#   • No quadro C (9) o pé direito pousa com a bola no ponto em que ela fica no andar; daí em diante o shape segue a BOLA do
#     pé direito → ela não escorrega nem recua. No q20 a pose é a do andar, então os dois pés caem nos pontos do andar.
#   • O pé esquerdo faz a troca de base (a mesma do clipe aprovado) LEVANTADO (SOBE_E mm a mais) nos quadros C+1…15 e pousa no
#     q16 já com a bola no ponto do andar (IK no plano do shape nos q16…20, diluído nos q14–15).
#   • Trajetória do pé direito no ar: a mais suave possível (mínimos quadrados da aceleração) entre a velocidade do laço
#     (q24→q25) e o pouso parado; arco de ALT mm; perna por IK de 2 ossos; o pé gira só em volta da normal do shape.
# Rodar no arquivo leve depois de rodar_entra_sai.py e e2_exato.py, e antes de bracos_sai.py, limite_final.py e reparo.py.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import numpy as np, json
PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/"
C = globals().get("C", 9); ALT = globals().get("ALT", 10.0) / 1000.0; SOBE_E = globals().get("SOBE_E", 2.0) / 1000.0; POUSO_E = 16
ap = json.load(open(PASTA + "apoio.json")); A_L = Vector(ap["A_L"])
Wi3 = W.inverted().to_3x3()
SAI = "xl_remar_sai_v2"; LACO = "xl_remar_v2"; ANDAR = "xl_andar_v2"; NQ = 21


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
def chave_perna(l, f):
    for b in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[b].keyframe_insert("rotation_quaternion", frame=f)
def mover_pe(l, d_rel):
    """Desloca o tornozelo de d_rel (m, eixos do shape: x, y no plano, z = normal) mantendo a orientação do pé no mundo."""
    R = T().to_3x3(); m0 = P[l + 'Foot'].matrix.copy(); mover_tornozelo(l, Wi3 @ (R @ d_rel)); upd()
    m = m0.copy(); m.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m; upd(); return m0
def linear_shape():
    for fc in _cb(bpy.data.actions[SAI + "_skate"]).fcurves:
        if fc.data_path == "location":
            for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
            fc.update()


# pontos do andar (quadro 0): bola do pé direito e do esquerdo em relação ao shape
usar(ANDAR); sc.frame_set(0); upd(); T_R = rel('RightToeBase').copy(); T_L = rel('LeftToeBase').copy()
print("andar q0, em relação ao shape (mm): bola D", [round(c * 1000) for c in T_R], "bola E", [round(c * 1000) for c in T_L], "| tornozelo E", [round(c * 1000) for c in rel('LeftFoot')])
usar(LACO); Lq = {}
for f in (23, 24, 25):
    sc.frame_set(f); upd(); Lq[f] = (rel('RightFoot').copy(), rel('RightToeBase').copy())

# ---- 1. shape q0…C: segue a bola do pé esquerdo (q0: tornozelo esquerdo no ponto A_L, como no laço)
usar(SAI); loc = {}
sc.frame_set(0); upd(); d = rel('LeftFoot') - A_L; l = SK.location.copy(); l.x += d.x; l.y += d.y; loc[0] = l
SK.location = l; upd(); BOLA_E0 = rel('LeftToeBase').copy()
for f in range(1, C + 1):
    sc.frame_set(f); upd(); d = rel('LeftToeBase') - BOLA_E0; l = SK.location.copy(); l.x += d.x; l.y += d.y; loc[f] = l
for f in range(0, C + 1):
    sc.frame_set(f); SK.location = loc[f]; SK.keyframe_insert("location", frame=f)
linear_shape()

# ---- 2. pouso do pé direito no quadro C: bola no ponto do andar (altura e orientação do pé como estão)
sc.frame_set(C); upd(); d = T_R - rel('RightToeBase'); d.z = 0.0; mover_pe('Right', d); chave_perna('Right', C)
print(f"q{C}: pé direito levado {d.length * 1000:.0f} mm até o ponto de pouso; bola D agora", [round(c * 1000, 1) for c in rel('RightToeBase')])

# ---- 3. shape C+1…20: segue a bola do pé direito
for f in range(C + 1, NQ):
    sc.frame_set(f); upd(); d = rel('RightToeBase') - T_R; l = SK.location.copy(); l.x += d.x; l.y += d.y; loc[f] = l
for f in range(C + 1, NQ):
    sc.frame_set(f); SK.location = loc[f]; SK.keyframe_insert("location", frame=f)
linear_shape()

# ---- 4. voo do pé direito, q1…C−1
Sq = {}
for f in range(0, NQ):
    sc.frame_set(f); upd(); Sq[f] = (rel('RightFoot').copy(), rel('RightToeBase').copy())
print("salto q25 do laço × q0 da saída (mm): tornozelo", round((Lq[25][0] - Sq[0][0]).length * 1000, 2), "bola", round((Lq[25][1] - Sq[0][1]).length * 1000, 2))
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
    return sai, [(cad[k + 1] - 2 * cad[k] + cad[k - 1]).length * 100 for k in range(1, len(cad) - 1)]
alvo = {}
for i, nome in ((0, 'tornozelo D'), (1, 'bola D')):
    alvo[i], ac = resolver(i)
    print(f"{nome}: aceleração prevista no plano, do q24 do laço em diante (cm/q²):", [round(v, 1) for v in ac], "| maior", round(max(ac), 1))
for f in LIVRES:
    sc.frame_set(f); upd(); sA, sT = Sq[f]; nA, nT = alvo[0][f], alvo[1][f]
    t = f / float(C); sobe = ALT * 4.0 * t * (1.0 - t)
    d = Vector((nA.x - sA.x, nA.y - sA.y, sobe)); m0 = mover_pe('Right', d)
    a0 = math.atan2(sT.y - sA.y, sT.x - sA.x); a1 = math.atan2(nT.y - nA.y, nT.x - nA.x); ang = (a1 - a0 + math.pi) % (2 * math.pi) - math.pi
    eixo = (Wi3 @ (T().to_3x3() @ Vector((0, 0, 1)))).normalized(); rot = Matrix.Rotation(ang, 3, eixo)
    m = (rot @ m0.to_3x3()).to_4x4(); m.translation = P['RightFoot'].matrix.translation; P['RightFoot'].matrix = m; upd()
    chave_perna('Right', f); bm = bio.medir()
    print(f"q{f} D: tornozelo {d.length * 1000:.0f} mm (sobe {sobe * 1000:.1f}), giro do pé {math.degrees(ang):.1f}° | tornozelo° {bm['Right_tornozelo']:.1f} | fora {bio.fora(bm)}")

# ---- 5. pé esquerdo: troca de base levantado (C+1…15) e pouso no q16 com a bola no ponto do andar
dp = {}
for f in range(POUSO_E, NQ):
    sc.frame_set(f); upd(); d = T_L - rel('LeftToeBase'); d.z = 0.0; dp[f] = d.copy()
    if d.length > 1e-5: mover_pe('Left', d); chave_perna('Left', f)
print("pé esquerdo: bola levada ao ponto do andar nos q16…20 (mm):", [round(dp[f].length * 1000, 1) for f in sorted(dp)])
for f, w in ((POUSO_E - 1, 0.6), (POUSO_E - 2, 0.25)):
    if f <= C: continue
    sc.frame_set(f); upd(); mover_pe('Left', dp[POUSO_E] * w); chave_perna('Left', f)
for f in range(C + 1, POUSO_E):
    sc.frame_set(f); upd(); mover_pe('Left', Vector((0, 0, SOBE_E))); chave_perna('Left', f)
print(f"pé esquerdo: +{SOBE_E * 1000:.1f} mm de altura nos q{C + 1}…{POUSO_E - 1}")
sc.frame_set(0); upd()
print("saida_pes pronto | pouso D no q", C, "| pouso E no q", POUSO_E)
