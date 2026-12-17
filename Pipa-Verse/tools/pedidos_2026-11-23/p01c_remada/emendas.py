# P01c: emendas entre os clipes (como o Skate.cs troca): fim da entrada → remar q0 (sem mistura) e remar q25 → sai q0 (com mistura).
# Diferença (mm) de joelho/tornozelo/ponta direitos e esquerdos em relação ao QUADRIL, antes e depois.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
OS = ['RightLeg', 'RightFoot', 'RightToeBase', 'LeftLeg', 'LeftFoot', 'LeftToeBase']
def rel(acao, f):
    G.animation_data.action = bpy.data.actions[acao]; sc.frame_set(f); upd(); h = PH('Hips'); return {o: PH(o) - h for o in OS}
def rel_shape(acao, f):
    """Posição dos ossos em relação ao SHAPE (é pelo shape que o Skate.cs encaixa os clipes)."""
    G.animation_data.action = bpy.data.actions[acao]; SK.animation_data.action = bpy.data.actions[acao + "_skate"]; sc.frame_set(f); upd()
    Ti = (SK.matrix_world @ M0.inverted()).inverted(); return {o: Ti @ PH(o) for o in OS}
for suf in ("_APROVADA", "_v2"):
    a = rel_shape("xl_remar_entra" + suf, 14); b = rel_shape("xl_remar" + suf, 0); c = rel_shape("xl_remar" + suf, 25); d = rel_shape("xl_remar_sai" + suf, 0); e = rel_shape("xl_remar_sai" + suf, 20); g = rel_shape("xl_andar" + suf, 0)
    print(suf, "SHAPE entra q14 → remar q0:", {o: round((a[o] - b[o]).length * 1000) for o in OS})
    print(suf, "SHAPE remar q25 → sai q0  :", {o: round((c[o] - d[o]).length * 1000) for o in OS})
    print(suf, "SHAPE sai q20 → andar q0  :", {o: round((e[o] - g[o]).length * 1000) for o in OS})
for suf in ("_APROVADA", "_v2"):
    a = rel("xl_remar_entra" + suf, 14); b = rel("xl_remar" + suf, 0); c = rel("xl_remar" + suf, 25); d = rel("xl_remar_sai" + suf, 0)
    print(suf, "entra q14 → remar q0:", {o: round((a[o] - b[o]).length * 1000) for o in OS})
    print(suf, "remar q25 → sai q0  :", {o: round((c[o] - d[o]).length * 1000) for o in OS})
    e = rel("xl_remar_sai" + suf, 20); g = rel("xl_andar" + suf, 0)
    print(suf, "sai q20 → andar q0  :", {o: round((e[o] - g[o]).length * 1000) for o in OS})
G.animation_data.action = bpy.data.actions["xl_andar_APROVADA"]; SK.animation_data.action = bpy.data.actions["xl_andar_APROVADA_skate"]; sc.frame_set(0); upd()
print("andar q0: pé × shape distância real (mm) E, D:", [round(dist_real(l) * 1000, 1) for l in ('Left', 'Right')])
# fase do pé esquerdo na saída (original): está no ar girando?
G.animation_data.action = bpy.data.actions["xl_remar_sai_APROVADA"]; SK.animation_data.action = bpy.data.actions["xl_remar_sai_APROVADA_skate"]; ant = None
for f in range(21):
    sc.frame_set(f); upd(); a = PH('LeftFoot'); t_ = PH('LeftToeBase'); d = t_ - a; yaw = math.degrees(math.atan2(d.x, -d.y))
    print(f"sai q{f}: pé E distância real {dist_real('Left') * 1000:.1f} mm, direção {yaw:.1f}°, ponta andou {((t_ - ant).length * 1000 if ant else 0):.1f} mm")
    ant = t_.copy()
