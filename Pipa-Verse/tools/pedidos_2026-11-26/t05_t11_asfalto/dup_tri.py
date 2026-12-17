# -*- coding: utf-8 -*-
"""Conta triangulos repetidos (mesmas 3 posicoes, em cm) em cada submalha de um Mesh .asset."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from malha_unity import ler_malha
import numpy as np

def chaves(P, t):
    k = np.round(P[t] * 100).astype(np.int64)            # (n,3,3)
    ordem = np.lexsort((k[:, :, 2], k[:, :, 1], k[:, :, 0]), axis=-1) if False else None
    k = np.array([sorted(map(tuple, tri)) for tri in k])   # vertices em ordem
    return k.reshape(len(t), 9)

def relatorio(caminho):
    m = ler_malha(caminho); P = m["pos"]
    print(m["nome"], "vertices", len(P), "tri/sub", [len(t) for t in m["sub"]])
    for i, t in enumerate(m["sub"]):
        if not len(t):
            continue
        k = chaves(P, t)
        u, inv, c = np.unique(k, axis=0, return_inverse=True, return_counts=True)
        n = np.cross(P[t[:, 1]] - P[t[:, 0]], P[t[:, 2]] - P[t[:, 0]]); area = 0.5 * np.linalg.norm(n, axis=1)
        extra = c[inv.ravel()] > 1
        print("  sub %d: %d tri, %.0f m2; tri com copia exata: %d (copias extras %d, %.0f m2 extras)" % (
            i, len(t), area.sum(), int((c > 1).sum()), int((c - 1).sum()),
            sum(area[inv.ravel() == j][1:].sum() for j in np.nonzero(c > 1)[0])))

if __name__ == "__main__":
    for a in sys.argv[1:]:
        relatorio(a)
