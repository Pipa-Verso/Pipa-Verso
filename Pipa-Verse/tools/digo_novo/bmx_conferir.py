# Conferência na MALHA para as BMX do Digo: bunda × selim (altura do selim), pele das mãos × manopla, sola × pedal.
import bpy, sys, importlib, math, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); import digo_bmx_base as B; importlib.reload(B); from digo_bmx_base import *
ACAO = globals().get("ACAO", "digo_pedalar_sentado_bmx")
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = bpy.data.actions[ACAO]; f0, f1 = map(int, R.animation_data.action.frame_range)
g = L_._grupos(); dom = g["dom"]
co0 = np.array([v.co for v in M.data.vertices]) if False else None
bunda = np.isin(dom, ["Hips", "LeftUpLeg", "RightUpLeg"])
maos = {L: np.nonzero(np.array([d.startswith(f"{L}Hand") for d in dom]))[0] for L, _ in LADOS}
pes = {L: np.nonzero(np.isin(dom, [f"{L}Foot", f"{L}ToeBase"]))[0] for L, _ in LADOS}
z_bunda = 9; pen_mao = {L: 9 for L, _ in LADOS}; sola = {L: [9, -9] for L, _ in LADOS}
for f in range(f0, f1 + 1, 2):
    bpy.context.scene.frame_set(f); co, no = malha_atual()
    b = co[bunda]; m = (np.abs(b[:, 0]) < 0.06) & (b[:, 1] > SELIM_TOPO_JOGADOR.y - 0.08) & (b[:, 1] < SELIM_TOPO_JOGADOR.y + 0.08)
    if m.any(): z_bunda = min(z_bunda, float(b[m, 2].min()))
    for L, _ in LADOS:
        c = np.array(MANOPLA[L]); p = co[maos[L]]; v = p - c; d = np.sqrt(v[:, 1] ** 2 + v[:, 2] ** 2)
        perto = np.abs(v[:, 0]) < 0.07
        if perto.any(): pen_mao[L] = min(pen_mao[L], float(d[perto].min()) - R_MANOPLA)
        th = 2 * math.pi * (f - 1) / 36; pc = np.array(pedal(L, th)); pp = co[pes[L]]
        sob = (np.abs(pp[:, 0] - pc[0]) < 0.047 * ESC) & (np.abs(pp[:, 1] - pc[1]) < 0.039 * ESC)
        if sob.any():
            gap = float(pp[sob, 2].min()) - (pc[2] + PEDAL_TOPO); sola[L] = [min(sola[L][0], gap), max(sola[L][1], gap)]
print(f"bunda sobre o selim: ponto mais baixo {z_bunda:.3f} m (selim escalado, subido: topo {SELIM_TOPO_JOGADOR.z:.3f}; selim original {0.686 * ESC:.3f})")
print("pele da mão − superfície da manopla (mm, negativo = dentro):", {k: round(1000 * v, 1) for k, v in pen_mao.items()})
print("sola − topo do pedal (mm):", {k: [round(1000 * x, 1) for x in v] for k, v in sola.items()})
for t in R.animation_data.nla_tracks: t.mute = False
# corpo × peças da bike (quadro, selim, guidão, garfo): menor distância (KD na bike)
import bmx_pecas as BP; importlib.reload(BP)
from mathutils.kdtree import KDTree
R.animation_data.action = bpy.data.actions[ACAO]
nomes_b = [n for n in BP.PECAS if n.startswith(("Frameset", "Seat", "Iron", "Bars", "Stem", "Forks", "Crank", "Dental", "Chain", "Back Wheel", "Front Wheel"))]
pior_b = (9, None, None)
for t in R.animation_data.nla_tracks: t.mute = True
corpo = np.nonzero(~np.array([d.startswith(("LeftHand", "RightHand")) for d in dom]))[0][::3]
for f in range(f0, f1 + 1, 4):
    bpy.context.scene.frame_set(f); BP.colocar(2 * math.pi * (f - 1) / 36); bpy.context.view_layer.update()
    pts = []
    for n in nomes_b:
        o = BP.PECAS[n]; me_ = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        pts += [(o.matrix_world @ v.co, n) for v in me_.vertices]; o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    kd = KDTree(len(pts))
    for i, (p, n) in enumerate(pts): kd.insert(p, i)
    kd.balance(); co, _ = malha_atual()
    for i in corpo:
        _, j, d = kd.find(co[i])
        if d < pior_b[0]: pior_b = (d, pts[j][1], f)
print("corpo × bike (inclui pneus): menor distância %.1f mm (peça %s, quadro %s)" % (1000 * pior_b[0], pior_b[1], pior_b[2]))
for t in R.animation_data.nla_tracks: t.mute = False
