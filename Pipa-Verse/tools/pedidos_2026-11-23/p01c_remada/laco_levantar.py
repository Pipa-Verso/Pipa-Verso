# P01c 24/11/2026 — LAÇO (xl_remar_v2): nos q23–27 o pé direito PASSA por cima do shape a 0,5–0,7 mm, sem apoiar; por estar a
# menos de 1 mm contava como pé em contato andando 99 mm por quadro. Aqui ele passa 1,2 mm mais alto nos q23, 24, 26 e 27
# (IK de 2 ossos, orientação do pé mantida). O q25 NÃO é tocado: é a pose que emenda com a saída.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
SOBE = globals().get("SOBE_LACO", 1.2) / 1000.0; QS = (23, 24, 26, 27); nome = "xl_remar_v2"; l = 'Right'; Wi3 = W.inverted().to_3x3()
a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
if a.get("p01c_laco_levantar"): raise RuntimeError("laco_levantar já foi aplicado")
def mover_tornozelo(l, delta):
    H = P[l + 'UpLeg'].head.copy(); K = P[l + 'Leg'].head.copy(); A = P[l + 'Foot'].head.copy(); A2 = A + delta
    L1 = (K - H).length; L2 = (A - K).length; u = (A - H).normalized(); u2 = A2 - H; d = min(u2.length, (L1 + L2) * 0.9995); u2.normalize()
    polo = (K - H) - u * (K - H).dot(u); polo = (u.rotation_difference(u2) @ polo).normalized()
    aa = (L1 * L1 - L2 * L2 + d * d) / (2 * d); h = math.sqrt(max(0.0, L1 * L1 - aa * aa)); K2 = H + u2 * aa + polo * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', K2 - H); girar_seg(P[l + 'Leg'], l + 'Foot', (H + u2 * d) - P[l + 'Leg'].head)
res = []
for f in QS:
    sc.frame_set(f); upd(); d0 = dist_real(l); n = (Wi3 @ ((SK.matrix_world @ M0.inverted()).to_3x3() @ Vector((0, 0, 1)))).normalized()
    m0 = P[l + 'Foot'].matrix.copy(); mover_tornozelo(l, n * SOBE); upd(); m = m0.copy(); m.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m; upd()
    for b in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[b].keyframe_insert("rotation_quaternion", frame=f)
    d1 = dist_real(l); res.append((f, None if d0 is None else round(d0 * 1000, 2), None if d1 is None else round(d1 * 1000, 2)))
a["p01c_laco_levantar"] = "24/11: pé direito 1,2 mm mais alto nos q23, 24, 26, 27"
print("laco_levantar (quadro, tênis D × shape antes, depois mm):", res)
