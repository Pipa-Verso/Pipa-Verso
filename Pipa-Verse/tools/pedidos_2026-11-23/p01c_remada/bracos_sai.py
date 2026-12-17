# P01c 24/11/2026 — depois do saida_pouso.py: a perna direita passou a voar por baixo da mão nos quadros 3–7 da saída e a mão
# entrou na coxa/joelho (até 26 mm). Mesmo passo 5 do gerar_v2.py (braço gira no ombro o mínimo para a malha sair com folga,
# rotação suavizada no tempo e reconferida), só em xl_remar_sai_v2. O giro é zerado em rampa nos quadros de emenda (q0 = q25 do
# laço e q20 = q0 do andar ficam EXATAMENTE como estão). Rodar depois de saida_pouso.py e antes de limite_final.py e reparo.py.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
from mathutils import Quaternion
Wi3 = W.inverted().to_3x3(); FOLGA_B = 0.004; BR = ['Left', 'Right']; NOME = "xl_remar_sai_v2"
a = bpy.data.actions[NOME]
G.animation_data.action = a
if G.animation_data.action_slot is None and a.slots: G.animation_data.action_slot = a.slots[0]
s = bpy.data.actions[NOME + "_skate"]; SK.animation_data.action = s
if SK.animation_data.action_slot is None and s.slots: SK.animation_data.action_slot = s.slots[0]
n = int(a.frame_range[1]) + 1
JAN = [0.0, 0.3, 0.75] + [1.0] * (n - 6) + [0.75, 0.3, 0.0]      # peso do giro por quadro: 0 nas duas emendas


def braco_livre(l, vs=None):
    vs = vs or _malha(); raiz = PH(_RAIZ['braco_' + l])
    tronco = [p for p in _ALVOS['braco_' + l]['corpo'] if not any((vs[i] - raiz).length < 0.10 for i in p)]
    arv = BVHTree.FromPolygons(vs, _POL_PERNAS + tronco); menor = 9.0; dentro = 0; pv = None; pn = None
    for i in _BRACO[l]:
        if (vs[i] - raiz).length < 0.12: continue
        loc, nrm, k, d = arv.find_nearest(vs[i], 0.12)
        if loc is None: continue
        if (vs[i] - loc).dot(nrm) < 0:
            c = 0
            for dd in _DIRS:
                h = arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6)
                if h[0] is not None and h[1].dot(dd) > 0: c += 1
            if c >= 5: dentro += 1; d = -d
        if d < menor: menor = d; pv = vs[i].copy(); pn = nrm.copy()
    return menor, dentro, pv, pn


def livrar_braco(l):
    d = 9.0; den = 0
    for it in range(16):
        d, den, pv, pn = braco_livre(l)
        if (den == 0 and d >= FOLGA_B) or pv is None: break
        om = P[l + 'Arm'].head.copy(); v = (W.inverted() @ pv) - om; nA = (Wi3 @ pn).normalized(); eixo = v.cross(nA)
        if eixo.length < 1e-6: break
        falta = (FOLGA_B - d) + 0.002; girar_em(P[l + 'Arm'], eixo.normalized(), min(0.12, falta / max(0.08, v.length)))
    return d, den


def _rv(q):
    eixo, ang = q.to_axis_angle(); return Vector(eixo) * ang
def _qd(r):
    return Quaternion(r.normalized(), r.length) if r.length > 1e-9 else Quaternion()
def viz(f, k): return max(0, min(n - 1, f + k))


# pose de partida de cada quadro (guardada: cada rodada parte dela, não da anterior)
R_INI = {l: [] for l in BR}; antes = {}
for f in range(n):
    sc.frame_set(f); upd()
    for l in BR: R_INI[l].append(P[l + 'Arm'].matrix.copy())
    antes[f] = {l: braco_livre(l)[:2] for l in BR}
print("antes (quadro: E mm/dentro, D mm/dentro):", {f: tuple((round(antes[f][l][0] * 1000, 1), antes[f][l][1]) for l in BR) for f in range(n) if any(antes[f][l][1] or antes[f][l][0] < FOLGA_B for l in BR)})
def por(l, f, r):
    m = (_qd(r).to_matrix() @ R_INI[l][f].to_3x3().normalized()).to_4x4(); m.translation = R_INI[l][f].translation; P[l + 'Arm'].matrix = m; upd()
PESOS = ((-2, 1), (-1, 2), (0, 3), (1, 2), (2, 1))
def suavizar(rs):
    for _ in range(3):
        rs = [sum((rs[viz(f, k)] * w_ for k, w_ in PESOS), Vector((0, 0, 0))) / sum(w_ for _, w_ in PESOS) for f in range(n)]
    return [rs[f] * JAN[f] for f in range(n)]
apl = {}
for l in BR:
    pedido = []
    for f in range(n):
        sc.frame_set(f); upd(); R0 = P[l + 'Arm'].matrix.to_3x3().normalized(); livrar_braco(l)
        pedido.append(_rv((P[l + 'Arm'].matrix.to_3x3().normalized() @ R0.inverted()).to_quaternion())); P[l + 'Arm'].matrix = R_INI[l][f]; upd()
    if max(p.length for p in pedido) < 1e-6:
        apl[l] = None; print("braço", l, ": nada a fazer"); continue
    ruins = []
    for rodada in range(24):
        sv = suavizar(pedido); ruins = []
        for f in range(n):
            sc.frame_set(f); upd(); por(l, f, sv[f])
            d, den, pv, pn = braco_livre(l)
            if (den or d < FOLGA_B * 0.5) and JAN[f] > 0:
                ruins.append(f); R0 = R_INI[l][f].to_3x3().normalized(); livrar_braco(l)
                pedido[f] = _rv((P[l + 'Arm'].matrix.to_3x3().normalized() @ R0.inverted()).to_quaternion()) * 1.3 / max(JAN[f], 0.3)
                for k in (-3, -2, -1, 1, 2, 3):
                    g = viz(f, k)
                    if pedido[g].length < pedido[f].length * 0.9: pedido[g] = pedido[g].lerp(pedido[f], 0.6)
            P[l + 'Arm'].matrix = R_INI[l][f]; upd()
        if not ruins: break
    apl[l] = sv; print("braço", l, ": rodadas", rodada + 1, "| quadros ainda sem folga", ruins, "| giro máx (°)", round(max(math.degrees(r.length) for r in sv), 1))
pior = 9.0
for f in range(n):
    sc.frame_set(f); upd()
    for l in BR:
        if apl[l] is None or apl[l][f].length < 1e-9: continue
        por(l, f, apl[l][f]); P[l + 'Arm'].keyframe_insert("rotation_quaternion", frame=f)
    for l in BR:
        d, den, pv, pn = braco_livre(l); pior = min(pior, d if den == 0 else -abs(d))
print("braço × pernas/tronco na saída: pior distância depois", round(pior * 1000, 1), "mm")
# continuidade de sinal dos quatérnions dos dois braços
cb = a.layers[0].strips[0].channelbag(a.slots[0])
for b in ('LeftArm', 'RightArm'):
    fcs = [cb.fcurves.find(f'pose.bones["{b}"].rotation_quaternion', index=i) for i in range(4)]
    if None in fcs: continue
    ant = None
    for k in range(len(fcs[0].keyframe_points)):
        q = [fc.keyframe_points[k].co[1] for fc in fcs]
        if ant is not None and sum(x * y for x, y in zip(q, ant)) < 0:
            for fc in fcs:
                kp = fc.keyframe_points[k]; kp.co[1] = -kp.co[1]; kp.handle_left[1] = -kp.handle_left[1]; kp.handle_right[1] = -kp.handle_right[1]
            q = [-x for x in q]
        ant = q
    for fc in fcs: fc.update()
print("bracos_sai pronto")
