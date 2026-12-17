# P05: deformação por TRECHOS — a mesma conta do p05_patch_setores.cs (linhas 66–74): pontos de controle (s, d) ordenados; se o 1º s > 0
# entra (0, 0); se o último s < 1 entra (1, 0); cada vértice anda o d interpolado entre os dois controles em volta do seu s.
import numpy as np
def deslocamentos(s, ctrl):
    xs = sorted(ctrl); pts = [(x, np.asarray(ctrl[x], float)) for x in xs]
    if pts[0][0] > 0: pts.insert(0, (0.0, np.zeros(3)))
    if pts[-1][0] < 1: pts.append((1.0, np.zeros(3)))
    X = np.array([p[0] for p in pts]); D = np.array([p[1] for p in pts])
    j = np.clip(np.searchsorted(X, s, side="left"), 1, len(X) - 1)   # como o C#: j = 1; while (j < n-1 && xs[j] < s) j++
    t = np.where(X[j] > X[j - 1], (s - X[j - 1]) / np.maximum(X[j] - X[j - 1], 1e-9), 0.0); t = np.clip(t, 0, 1)
    return D[j - 1] + (D[j] - D[j - 1]) * t[:, None]
