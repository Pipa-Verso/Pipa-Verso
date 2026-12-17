# P05 (26/11): cruzeta de baixo de um poste PELA MALHA — usada pelo gerador (iso_v2.py), pela simulação (sim_ops.py) e pelo censo (iso_censo.py).
# Cruzeta = a face plana horizontal mais baixa acima de 5 m cujos vértices NO MESMO NÍVEL (±1 cm) se espalham ≥ 1,5 m na horizontal; o topo é
# o nível plano mais alto até 15 cm acima. A extensão útil (onde a ponta pode ir) vem só dos vértices dessa laje — o braço da luminária
# (inclinado, 7,60–7,96 m), a cabeça da luminária (≤ 8,17 m, mais estreita) e a caixa (5–6 m, < 1,5 m) não entram.
import numpy as np
def cruzeta(v):
    o = v["o"]; W = np.vstack([P for _, P, _ in v["partes"]]) - o
    m6 = (W[:, 1] > 3.0) & (W[:, 1] < 6.8); tr = np.median(W[m6][:, [0, 2]], axis=0) if m6.any() else np.zeros(2)
    niveis = []
    for y in np.unique(np.round(W[W[:, 1] > 5.0][:, 1], 2)):
        m = np.abs(W[:, 1] - y) <= 0.01
        if m.sum() >= 4 and max(np.ptp(W[m][:, 0]), np.ptp(W[m][:, 2]), np.linalg.norm(np.ptp(W[m][:, [0, 2]], axis=0))) >= 1.5: niveis.append(y)
    if not niveis: return None
    yc = min(niveis); topo = max(y for y in niveis if y <= yc + 0.15)
    C = W[np.abs(W[:, 1] - topo) <= 0.01]   # só a FACE DE CIMA da cruzeta (a cabeça da luminária chega a 8,17 m, abaixo dela)
    tr = C[:, [0, 2]].mean(0)   # centro = meio da face de cima da cruzeta (no poste com caixa a malha fica a 1,1 m da origem e a caixa puxava a mediana)
    X = C[:, [0, 2]] - tr; u = np.linalg.svd(X - X.mean(0))[2][0]; pr = X @ u
    return dict(o=o, tr=tr, u=u, yc=yc, topo=topo, pmin=pr.min(), pmax=pr.max())
