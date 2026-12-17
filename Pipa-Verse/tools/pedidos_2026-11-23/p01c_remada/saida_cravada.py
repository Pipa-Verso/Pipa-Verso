# P01c 24/11/2026 — SAÍDA (xl_remar_sai_v2) com os PÉS CRAVADOS: pé em apoio não anda nem gira sobre a lixa.
# (Opção 2: é coreografia nova das PERNAS; quadril, tronco, cabeça e braços continuam os da saída. Só no arquivo leve.)
# Em relação ao shape:
#   • pé ESQUERDO: q0…13 cravado onde está no q0 (= q25 do laço): bola do pé parada e direção do pé parada;
#     q14–15 no ar (passo curto, levantado); q16…20 cravado no ponto e na direção do andar.
#   • pé DIREITO: q1…C−1 no ar, freando (trajetória de aceleração mínima a partir da velocidade do laço, arco de ALT mm);
#     do quadro C (9) ao q20 cravado no ponto e na direção do andar.
#   • o shape (só x, y) vai da posição "bola esquerda no lugar" para "bola direita no lugar" em curva suave (q0 → q16); a
#     diferença é absorvida pelas pernas por IK de 2 ossos, com o joelho acompanhando o giro do pé (GIRO_JOELHO).
#   • o calcanhar pode subir/descer (inclinação do pé livre): o ponto de contato é a bola do pé.
# Rodar depois de rodar_entra_sai.py e e2_exato.py; depois: bracos_sai.py, limite_final.py, reparo.py.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import numpy as np, json
PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/"
C = globals().get("C", 9); ALT = globals().get("ALT", 10.0) / 1000.0; SOBE_E = globals().get("SOBE_E", 3.0) / 1000.0
GIRO_JOELHO = globals().get("GIRO_JOELHO", 0.7); FIM_W = globals().get("FIM_W", 16); AR_E = (14, 15)
ap = json.load(open(PASTA + "apoio.json")); A_L = Vector(ap["A_L"])
Wi3 = W.inverted().to_3x3()
SAI = "xl_remar_sai_v2"; LACO = "xl_remar_v2"; ANDAR = "xl_andar_v2"; NQ = 21


def T(): return SK.matrix_world @ M0.inverted()
def rel(o): return T().inverted() @ (W @ P[o].head)
def _slot(o, a):
    o.animation_data.action = a
    if o.animation_data.action_slot is None and a.slots: o.animation_data.action_slot = a.slots[0]
def usar(ac): _slot(G, bpy.data.actions[ac]); _slot(SK, bpy.data.actions[ac + "_skate"])
def _cb(a): return a.layers[0].strips[0].channelbag(a.slots[0])
def _ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
def chave_perna(l, f):
    for b in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[b].keyframe_insert("rotation_quaternion", frame=f)
def normal_arm(): return (Wi3 @ (T().to_3x3() @ Vector((0, 0, 1)))).normalized()
def dire(l):
    d = rel(l + 'ToeBase') - rel(l + 'Foot'); return math.atan2(d.y, d.x)
def dang(a1, a0): return (a1 - a0 + math.pi) % (2 * math.pi) - math.pi


def perna_para(l, alvo_A, giro):
    """IK de 2 ossos: tornozelo em alvo_A (espaço da armadura); o joelho gira `giro` rad em volta do eixo quadril→tornozelo."""
    H = P[l + 'UpLeg'].head.copy(); K = P[l + 'Leg'].head.copy(); A = P[l + 'Foot'].head.copy()
    L1 = (K - H).length; L2 = (A - K).length; u = (A - H).normalized(); u2 = alvo_A - H; d = min(u2.length, (L1 + L2) * 0.9995); falta = u2.length - d; u2.normalize()
    polo = (K - H) - u * (K - H).dot(u)
    if polo.length < 1e-5: return 9.0
    polo = (u.rotation_difference(u2) @ polo).normalized()
    if abs(giro) > 1e-6: polo = (Matrix.Rotation(giro, 3, u2) @ polo).normalized()
    a = (L1 * L1 - L2 * L2 + d * d) / (2 * d); h = math.sqrt(max(0.0, L1 * L1 - a * a)); K2 = H + u2 * a + polo * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', K2 - H); upd(); girar_seg(P[l + 'Leg'], l + 'Foot', (H + u2 * d) - P[l + 'Leg'].head); upd(); return max(0.0, falta)


def cravar(l, f, bola, ang_alvo, sobe=0.0, chave=True):
    """Quadro f: pé l com a bola em `bola` (x, y em relação ao shape; altura como está + sobe) e direção ang_alvo (rad, no plano)."""
    sc.frame_set(f); upd(); R = T().to_3x3(); m0 = P[l + 'Foot'].matrix.copy(); ang = dang(ang_alvo, dire(l)); n = normal_arm()
    rot = Matrix.Rotation(ang, 3, n); m = (rot @ m0.to_3x3()).to_4x4(); m.translation = m0.translation; P[l + 'Foot'].matrix = m; upd()
    d = Vector((bola.x, bola.y, 0.0)) - rel(l + 'ToeBase'); d.z = sobe
    mfoot = P[l + 'Foot'].matrix.copy(); alvo_A = P[l + 'Foot'].head + Wi3 @ (R @ d)
    falta = perna_para(l, alvo_A, ang * GIRO_JOELHO)
    m = mfoot.copy(); m.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m; upd()
    if chave: chave_perna(l, f)
    return d.length, ang, falta


# ---- referências: andar q0 e laço q23–25
usar(ANDAR); sc.frame_set(0); upd()
T_R = rel('RightToeBase').copy(); T_L = rel('LeftToeBase').copy(); ANG_R = dire('Right'); ANG_L = dire('Left')
usar(LACO); Lq = {}
for f in (23, 24, 25):
    sc.frame_set(f); upd(); Lq[f] = (rel('RightFoot').copy(), rel('RightToeBase').copy())

# ---- 1. duas trilhas de referência do shape (poses naturais): bola E no lugar do q0 / bola D no ponto do andar
usar(SAI); s = bpy.data.actions[SAI + "_skate"]
sc.frame_set(0); upd(); d = rel('LeftFoot') - A_L; l0 = SK.location.copy(); l0.x += d.x; l0.y += d.y
SK.location = l0; upd(); B_L0 = rel('LeftToeBase').copy(); ANG_L0 = dire('Left')
print("mm em relação ao shape — bola E no q0", [round(c * 1000) for c in B_L0], "| andar: bola E", [round(c * 1000) for c in T_L], "bola D", [round(c * 1000) for c in T_R],
      "| direção do pé (°): E q0", round(math.degrees(ANG_L0)), "E andar", round(math.degrees(ANG_L)), "D andar", round(math.degrees(ANG_R)))
SL = {}; SR = {}
for f in range(NQ):
    sc.frame_set(f); upd(); base = SK.location.copy()
    d = rel('LeftToeBase') - (B_L0 if f < AR_E[0] else T_L); a = base.copy(); a.x += d.x; a.y += d.y; SL[f] = a
    d = rel('RightToeBase') - T_R; b = base.copy(); b.x += d.x; b.y += d.y; SR[f] = b
SL[0] = l0
dif = [round((SL[f] - SR[f]).length * 1000) for f in range(NQ)]
print("diferença entre as duas trilhas por quadro (mm):", dif)
loc = {f: SL[f].lerp(SR[f], _ss(f / float(FIM_W))) for f in range(NQ)}; loc[0] = l0
for f in range(NQ):
    sc.frame_set(f); SK.location = loc[f]; SK.keyframe_insert("location", frame=f)
for fc in _cb(s).fcurves:
    if fc.data_path == "location":
        for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
        fc.update()

# ---- 2. pés cravados
rel_log = []
for f in range(1, AR_E[0]):
    rel_log.append((f, 'E') + tuple(round(x, 1) for x in (lambda r: (r[0] * 1000, math.degrees(r[1]), r[2] * 1000))(cravar('Left', f, B_L0, ANG_L0))))
for f in range(AR_E[1] + 1, NQ - 1):
    rel_log.append((f, 'E') + tuple(round(x, 1) for x in (lambda r: (r[0] * 1000, math.degrees(r[1]), r[2] * 1000))(cravar('Left', f, T_L, ANG_L))))
n_ar = len(AR_E) + 1
for i, f in enumerate(AR_E):
    t = (i + 1) / float(n_ar); b = B_L0.lerp(T_L, _ss(t)); a = ANG_L0 + dang(ANG_L, ANG_L0) * _ss(t)
    rel_log.append((f, 'E ar') + tuple(round(x, 1) for x in (lambda r: (r[0] * 1000, math.degrees(r[1]), r[2] * 1000))(cravar('Left', f, b, a, sobe=SOBE_E))))
for f in range(C, NQ - 1):
    rel_log.append((f, 'D') + tuple(round(x, 1) for x in (lambda r: (r[0] * 1000, math.degrees(r[1]), r[2] * 1000))(cravar('Right', f, T_R, ANG_R))))
print("cravados (quadro, pé, deslocamento mm, giro °, falta de alcance mm):", rel_log)

# ---- 3. voo do pé direito, q1…C−1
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
    nA, nT = alvo[0][f], alvo[1][f]; t = f / float(C); sobe = ALT * 4.0 * t * (1.0 - t)
    r = cravar('Right', f, nT, math.atan2(nT.y - nA.y, nT.x - nA.x), sobe=sobe); bm = bio.medir()
    print(f"q{f} D no ar: {r[0] * 1000:.0f} mm, giro {math.degrees(r[1]):.1f}°, falta {r[2] * 1000:.1f} | tornozelo° {bm['Right_tornozelo']:.1f} | fora {bio.fora(bm)}")
fora = {}
for f in range(NQ):
    sc.frame_set(f); upd(); x = bio.fora(bio.medir())
    if x: fora[f] = x
print("biomecânica fora depois de cravar:", fora)
sc.frame_set(0); upd(); print("saida_cravada pronto | pouso D no q", C, "| pé E no ar nos q", AR_E)
