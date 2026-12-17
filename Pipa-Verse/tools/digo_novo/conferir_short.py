# Região da cintura/nádega com peso na CANELA (defeito de pesos do modelo): quanto ela sai do lugar em relação ao quadril.
# Para cada quadro: maior desvio (mm) entre a posição do vértice e a posição que ele teria seguindo só o osso Hips.
import bpy, sys, importlib, math
import numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils import Matrix
ACAO = globals().get("ACAO", "digo_tropecar"); QS = globals().get("QS")
R.animation_data.action = None; zera(); bpy.context.view_layer.update(); co0, _ = malha_atual()
gi = {g.name: g.index for g in M.vertex_groups}
w = {L: np.zeros(len(M.data.vertices)) for L in ("Left", "Right")}
for v in M.data.vertices:
    for g in v.groups:
        for L in ("Left", "Right"):
            if g.group == gi[f"{L}Leg"]: w[L][v.index] = g.weight
SEL = {L: np.nonzero((co0[:, 2] > 0.5) & (w[L] > 0.3))[0] for L in ("Left", "Right")}
H0 = (mw @ R.data.bones["Hips"].matrix_local)
act = bpy.data.actions[ACAO]; R.animation_data.action = act
n0, n1 = int(act.frame_range[0]), int(act.frame_range[1])
res = []
for q in (QS or range(n0, n1 + 1)):
    sc.frame_set(q); bpy.context.view_layer.update(); co, _ = malha_atual()
    Hq = (mw @ PB["Hips"].matrix) @ H0.inverted()
    A = np.array(Hq)
    linha = [q]
    for L in ("Left", "Right"):
        p0 = co0[SEL[L]]; esper = p0 @ A[:3, :3].T + A[:3, 3]
        dev = np.linalg.norm(co[SEL[L]] - esper, axis=1).max()
        k = math.degrees((cab(f"{L}UpLeg") - cab(f"{L}Leg")).angle(cab(f"{L}Foot") - cab(f"{L}Leg")))
        linha += [round(dev * 1000), round(180 - k)]
    res.append(linha)
print("quadro | desvio esq (mm) | joelho esq (° dobra) | desvio dir (mm) | joelho dir (° dobra)")
for l in res: print(l)
