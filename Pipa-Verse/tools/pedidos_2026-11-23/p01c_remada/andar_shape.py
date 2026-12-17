# P01c 24/11/2026 — ANDAR (xl_andar_v2): a bola do pé direito somava 49,1 mm de arrasto em 300 quadros contra 44,1 no aprovado
# (tolerância do total: +3). O shape seguia só o tornozelo esquerdo; aqui ele passa a acompanhar K (15%) do vaivém da bola do pé
# direito: posição do shape += K·(bola D em relação ao shape no quadro − no quadro 0). Zero no q0 e no q299 (laço fecha, emendas
# iguais). Nenhum osso é tocado.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
K = globals().get("K_ANDAR", 0.15); nome = "xl_andar_v2"
a = bpy.data.actions[nome]; s = bpy.data.actions[nome + "_skate"]; G.animation_data.action = a; SK.animation_data.action = s; n = int(a.frame_range[1]) + 1
if s.get("p01c_andar_shape"): raise RuntimeError("andar_shape já foi aplicado")
def rel(o): return (SK.matrix_world @ M0.inverted()).inverted() @ (W @ P[o].head)
r = {}; loc = {}
for f in range(n):
    sc.frame_set(f); upd(); r[f] = rel('RightToeBase').copy(); loc[f] = SK.location.copy()
for f in range(n):
    d = (r[f] - r[0]) * K; l = loc[f].copy(); l.x += d.x; l.y += d.y; sc.frame_set(f); SK.location = l; SK.keyframe_insert("location", frame=f)
for fc in s.layers[0].strips[0].channelbag(s.slots[0]).fcurves:
    if fc.data_path == "location":
        for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
        fc.update()
s["p01c_andar_shape"] = "24/11: shape acompanha %.0f%% da bola do pé direito" % (K * 100)
print("andar_shape: maior correção do shape (mm)", round(max((r[f] - r[0]).length for f in range(n)) * K * 1000, 2), "| no último quadro", round((r[n - 1] - r[0]).length * K * 1000, 3))
