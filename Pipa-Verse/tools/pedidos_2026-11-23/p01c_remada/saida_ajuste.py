# P01c 24/11/2026 — SAÍDA (xl_remar_sai_v2, versão das 10:19): ajuste MÍNIMO para o arrasto dos pés não ser pior que o do clipe
# aprovado, quadro a quadro (critério do coordenador: tornozelo e bola, dois pés, ≤ aprovado + 1 mm). Não refaz a coreografia.
# Aplica o que o trilha_otima.py calculou (trilha_otima.json), tudo pequeno e suave:
#   • correção da posição do shape por quadro (zero no q0 e no q20: as emendas não mudam);
#   • deslocamento do tornozelo de cada pé no plano do shape (IK de 2 ossos, orientação do pé mantida) e giro do pé em volta
#     da normal do shape, zero no q0 e no q20;
#   • o pé direito FREIA NO AR nos quadros 1…AR_D (arco de ALT mm acima de onde estava) em vez de encostado no shape.
# Rodar no arquivo leve com a saída das 10:19; depois limite_final.py e reparo.py.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json
PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/"
J = json.load(open(PASTA + globals().get("ARQ", "trilha_otima.json"))); AR_D = J["AR_D"]; ALT = globals().get("ALT", 6.0) / 1000.0
Wi3 = W.inverted().to_3x3(); SAI = globals().get("ACAO", "xl_remar_sai_v2"); NQ = len(J["E"]); GIRO_JOELHO = globals().get("GIRO_JOELHO", 0.8); ESCALA_GIRO = globals().get("ESCALA_GIRO", 1.045)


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
def _cb(a): return a.layers[0].strips[0].channelbag(a.slots[0])


a = bpy.data.actions[SAI]; s = bpy.data.actions[SAI + "_skate"]; _slot(G, a); _slot(SK, s)
if a.get("p01c_ajuste") and not globals().get("PASSO2"): raise RuntimeError("saida_ajuste já foi aplicado nesta ação: partir de novo da versão das 10:19 (leve_sai_1019.py)")
# ---- 1. shape
antes = {}
for f in range(NQ):
    sc.frame_set(f); upd(); antes[f] = {o: rel(o).copy() for o in ('LeftFoot', 'LeftToeBase', 'RightFoot', 'RightToeBase')}
locs = {}
for f in range(NQ):
    sc.frame_set(f); upd(); l = SK.location.copy(); l.x += J["E"][f][0] / 1000.0; l.y += J["E"][f][1] / 1000.0; locs[f] = l
for f in range(NQ):
    sc.frame_set(f); SK.location = locs[f]; SK.keyframe_insert("location", frame=f)
for fc in _cb(s).fcurves:
    if fc.data_path == "location":
        for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
        fc.update()
sc.frame_set(1); upd(); t1 = rel('LeftFoot') - antes[1]['LeftFoot']
print("conferência do sinal: no q1 o tornozelo E andou em relação ao shape (mm)", [round(c * 1000, 1) for c in t1[:2]], "| esperado", [round(-c, 1) for c in J["E"][1]])
# ---- 2. pés
for f in range(1, NQ - 1):
    sc.frame_set(f); upd(); R = T().to_3x3(); n = (Wi3 @ (R @ Vector((0, 0, 1)))).normalized()
    for l, dk, gk in (('Left', 'dL', 'giroL_graus'), ('Right', 'dR', 'giroR_graus')):
        d = Vector((J[dk][f][0] / 1000.0, J[dk][f][1] / 1000.0, 0.0)); g = math.radians(J[gk][f]) * ESCALA_GIRO      # medido: o giro que fica na bola do pé é 95,5% do pedido
        if l == 'Right' and 1 <= f <= AR_D:
            t = f / float(AR_D + 1); d.z = ALT * 4.0 * t * (1.0 - t)
        if d.length < 2e-5 and abs(g) < 1e-5: continue
        m0 = P[l + 'Foot'].matrix.copy()
        if d.length >= 2e-5: mover_tornozelo(l, Wi3 @ (R @ d)); upd()
        m = (Matrix.Rotation(g, 3, n) @ m0.to_3x3()).to_4x4(); m.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m; upd()
        if abs(g) > 1e-4 and GIRO_JOELHO:                          # o joelho acompanha o giro do pé (a canela não deita mais sobre o pé: tornozelo fica como estava)
            H = P[l + 'UpLeg'].head.copy(); K = P[l + 'Leg'].head.copy(); A_ = P[l + 'Foot'].head.copy(); u = (A_ - H).normalized()
            K2 = H + Matrix.Rotation(g * GIRO_JOELHO * (1.0 if u.dot(n) > 0 else -1.0), 3, u) @ (K - H)
            girar_seg(P[l + 'UpLeg'], l + 'Leg', K2 - H); upd(); girar_seg(P[l + 'Leg'], l + 'Foot', A_ - P[l + 'Leg'].head); upd()
            m2 = m.copy(); m2.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m2; upd()
        for b in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[b].keyframe_insert("rotation_quaternion", frame=f)
fora = {}
for f in range(NQ):
    sc.frame_set(f); upd(); x = bio.fora(bio.medir())
    if x: fora[f] = x
a["p01c_ajuste"] = "24/11: arrasto dos pés ≤ aprovado + 1 mm (trilha_otima.json); pé direito freia no ar nos q1–%d" % AR_D
print("biomecânica fora depois do ajuste (antes do limite_final):", fora)
sc.frame_set(0); upd(); print("saida_ajuste pronto | pé direito no ar nos q1…%d (arco de %.0f mm)" % (AR_D, ALT * 1000))
