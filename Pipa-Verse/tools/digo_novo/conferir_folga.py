# Folga entre regiões que NÃO podem se tocar (17/10/2026, reprovação "perna entrando na bunda"): menor distância vértice-a-vértice
# (malha avaliada) entre canela/pé de cada lado × nádega/quadril/tronco e × a outra perna. < 5 mm = FALHA, < 15 mm = marcado.
import bpy, sys, importlib
import numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_)
from digo_lib import *
from mathutils.kdtree import KDTree
ACAO = globals().get("ACAO", "digo_tropecar")
act = bpy.data.actions[ACAO]; n0, n1 = int(act.frame_range[0]), int(act.frame_range[1])
dom = L_._grupos()["dom"].astype(str)
CORPO = np.nonzero(np.isin(dom, ["Hips", "Spine", "Spine1", "Spine2"]))[0][::2]
BAIXO = {L: np.nonzero(np.isin(dom, [f"{L}Leg", f"{L}Foot", f"{L}ToeBase"]))[0][::2] for L, _ in LADOS}
PERNA = {L: np.nonzero(np.isin(dom, [f"{L}UpLeg", f"{L}Leg", f"{L}Foot", f"{L}ToeBase"]))[0][::2] for L, _ in LADOS}
PARES = [(f"canela/pé {L[0]} × nádega/quadril/tronco", BAIXO[L], CORPO) for L, _ in LADOS] + \
        [(f"canela/pé {L[0]} × perna {('Right' if L == 'Left' else 'Left')[0]}", BAIXO[L], PERNA["Right" if L == "Left" else "Left"]) for L, _ in LADOS]
# canela/pé × a PRÓPRIA coxa/nádega (o short e a nádega pesam no UpLeg): longe do joelho (no repouso), onde a pele dobra junto
R.animation_data.action = None; zera(); bpy.context.view_layer.update(); co0, _ = malha_atual()
for L, _ in LADOS:
    kn = np.array(cab_rest(f"{L}Leg")); dist_j = np.linalg.norm(co0 - kn, axis=1)
    pe_canela = np.nonzero(np.isin(dom, [f"{L}Leg", f"{L}Foot", f"{L}ToeBase"]) & (dist_j > 0.18))[0][::2]   # pé e canela baixa
    coxa = np.nonzero(np.isin(dom, [f"{L}UpLeg"]) & (co0[:, 2] > 0.40))[0][::2]                               # coxa alta e nádega
    if globals().get("PROPRIA"): PARES.append((f"canela/pé {L[0]} × coxa/nádega {L[0]}", pe_canela, coxa))   # (ruído: pesos do modelo; só com PROPRIA)
R.animation_data.action = act
res = {n: (9.0, None) for n, _, _ in PARES}; marc = {}
for q in (globals().get("QS") or range(n0, n1 + 1)):
    sc.frame_set(q); co, _ = malha_atual()
    for nome, a, b in PARES:
        kd = KDTree(len(b))
        for i, t in enumerate(b): kd.insert(co[t], i)
        kd.balance()
        m = min(kd.find(co[i])[2] for i in a)
        if m < res[nome][0]: res[nome] = (m, q)
        if m < 0.015: marc.setdefault(nome, []).append((q, round(m * 1000, 1)))
print("FOLGA (menor distância entre as malhas; falha < 5 mm, marca < 15 mm):")
for nome, (m, q) in res.items(): print(f"  {nome}: {m * 1000:.1f} mm (q{q})")
print("abaixo de 15 mm:", {k: v for k, v in marc.items()} if marc else "nenhum")
