# P01c emendas, passo 3: depois da emenda exata e das trilhas finais, confere quadro a quadro os tênis de apoio contra o shape e, se
# algum cruza a malha / está dentro / a menos de 0,3 mm, sobe o tornozelo em passos de 0,3 mm (IK de 2 ossos, pé com a mesma orientação).
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
Wi3 = W.inverted().to_3x3()
def mover_tornozelo(l, delta):
    H = P[l + 'UpLeg'].head.copy(); K = P[l + 'Leg'].head.copy(); A = P[l + 'Foot'].head.copy(); A2 = A + delta
    L1 = (K - H).length; L2 = (A - K).length; u = (A - H).normalized(); u2 = A2 - H; d = min(u2.length, (L1 + L2) * 0.9995); u2.normalize()
    polo = (K - H) - u * (K - H).dot(u)
    if polo.length < 1e-5: return False
    polo = (u.rotation_difference(u2) @ polo).normalized()
    a = (L1 * L1 - L2 * L2 + d * d) / (2 * d); h = math.sqrt(max(0.0, L1 * L1 - a * a)); K2 = H + u2 * a + polo * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', K2 - H); girar_seg(P[l + 'Leg'], l + 'Foot', (H + u2 * d) - P[l + 'Leg'].head); return True
# 24/11: quadros de APOIO da saída (saida_ajuste.py): esquerdo q1–13 e q17–20, direito q6–20 — só nesses o tênis desce até 0,8 mm
BAIXAR = globals().get('BAIXAR', {'Left': list(range(1, 14)) + list(range(17, 21)), 'Right': list(range(6, 21))})
# 24/11: depois do ajuste de arrasto o shape anda alguns mm sob o pé de apoio (perto do nose a altura muda): o apoio é reassentado
# também no laço e na entrada. Quadros de emenda (pose exata) ficam de fora.
BAIXAR_A = globals().get('BAIXAR_A', {'xl_remar_sai_v2': BAIXAR, 'xl_remar_v2': {'Left': [f for f in range(1, 41) if f != 25], 'Right': []}, 'xl_remar_entra_v2': {'Left': list(range(1, 14)), 'Right': [1]}})
tot = 0
for nome in ("xl_andar_v2", "xl_remar_v2", "xl_remar_entra_v2", "xl_remar_sai_v2"):
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]; mex = []
    for f in range(int(a.frame_range[1]) + 1):
        sc.frame_set(f); upd(); nrm = ((SK.matrix_world @ M0.inverted()).to_3x3() @ Vector((0, 0, 1))).normalized(); nA = (Wi3 @ nrm).normalized()
        for l in ('Left', 'Right'):
            n = 0; m0 = P[l + 'Foot'].matrix.copy()
            for it in range(60):
                ruim = bool(corpo_x_obj(DECK).get('perna_' + l)) or pe_no_shape(DECK, nrm, 0.0)[l][0] > 0
                if not ruim:
                    d = dist_real(l); ruim = d < 0.0003
                if not ruim: break
                mover_tornozelo(l, nA * 0.0003); m = m0.copy(); m.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m; upd(); n += 1
            if n == 0 and f in BAIXAR_A.get(nome, {}).get(l, ()):                                                 # 24/11: só nos quadros refeitos da emenda laço→saída: tênis assentado que ficou entre 0,9 e 4 mm do shape desce até 0,8 mm (sem cruzar)
                d = dist_real(l)
                if d is not None and 0.0009 < d < 0.016:
                    desc = 0.0
                    for it in range(60):
                        dd = dist_real(l)
                        if dd is None or dd <= 0.0008: break
                        p_ = max(0.0001, (dd - 0.0008) * 0.6); mover_tornozelo(l, nA * -p_); m = m0.copy(); m.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m; upd(); desc += p_
                    n = -int(round(desc * 10000)) or -1
                    if bool(corpo_x_obj(DECK).get('perna_' + l)) or pe_no_shape(DECK, nrm, 0.0)[l][0] > 0 or dist_real(l) < 0.0003:
                        mover_tornozelo(l, nA * 0.0002); m = m0.copy(); m.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m; upd(); n += 2
                    if n:
                        for b in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[b].keyframe_insert("rotation_quaternion", frame=f)
                        mex.append((f, l[0], round(n * 0.1, 1)))
            elif n:
                for b in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[b].keyframe_insert("rotation_quaternion", frame=f)
                mex.append((f, l[0], round(n * 0.3, 1)))
    tot += len(mex); print(nome, "reparos (quadro, pé, mm):", mex)
print("reparo: total", tot)
