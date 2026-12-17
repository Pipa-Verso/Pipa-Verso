# Núcleo do corte (T03): dado um conjunto de faces voltadas para cima com PRIORIDADE total, cada face perde exatamente a área
# coberta por faces de prioridade maior no mesmo plano (±12 mm). Por indução a união das faces não muda (sem buraco) e nenhuma
# área fica coberta duas vezes (sem sobreposição). A parte que sobra é triangulada (Delaunay restrita do shapely) com vértices
# novos NO PLANO da face, dados por coordenadas baricêntricas da face original (atributos interpolados; nada se move).
import numpy as np, shapely
from shapely.geometry import Polygon, MultiPolygon
from shapely.ops import unary_union

TOL_D = 0.012     # distância ao plano para ser "mesmo plano"
COS = 0.98        # normais parecidas
A_MIN = 1e-7      # m²: abaixo disso é ruído numérico

PRIO = (("laje", 9), ("telhad", 9), ("cobert", 9), ("piso", 8), ("ponte", 7), ("passarela", 7), ("patamar", 7), ("corpo", 6), ("escada", 5))
BAIXA = ("paredes", "tijolo", "pedras", "alvenaria", "pilar", "tampa")
def prio_nome(n):
    n = n.lower()
    for k, v in PRIO:
        if k in n: return v
    for k in BAIXA:
        if k in n: return 1
    return 3
def prio_mat(n):
    n = (n or "").lower()
    for k, v in PRIO:
        if k in n: return v
    return 0

def base(n):
    u = np.cross(n, [0, 0, 1.0]) if abs(n[2]) < 0.9 else np.cross(n, [1.0, 0, 0]); u /= np.linalg.norm(u)
    return u, np.cross(n, u)

def bary(p, a, b, c):
    v0, v1, v2 = b - a, c - a, p - a
    d = v0[0] * v1[1] - v1[0] * v0[1]
    w1 = (v2[0] * v1[1] - v1[0] * v2[1]) / d; w2 = (v0[0] * v2[1] - v2[0] * v0[1]) / d
    return np.array([1 - w1 - w2, w1, w2])

def cortar(faces, chaves, alvos):
    """faces: (N,3,3) no espaço comum; chaves: lista de tuplas (maior = fica); alvos: lista de (i, candidatos) = face a cortar e
    faces que podem cobri-la. Devolve {i: None (sai inteira) | [3 baricêntricas por tri] (substituir)} só para faces alteradas."""
    n = np.cross(faces[:, 1] - faces[:, 0], faces[:, 2] - faces[:, 0]); a = np.linalg.norm(n, axis=1)
    nn = n / np.maximum(a, 1e-15)[:, None]
    res = {}
    for i, g in alvos:
        if True:
            ki = chaves[i]
            mais = [j for j in set(g) if j != i and chaves[j] > ki]
            if not mais: continue
            mais = np.array(mais)
            ok = (np.abs((faces[mais].reshape(-1, 3) - faces[i, 0]) @ nn[i]).reshape(-1, 3).max(1) < TOL_D) & ((nn[mais] @ nn[i]) > COS)
            mais = mais[ok]
            if not len(mais): continue
            u, v = base(nn[i])
            F2 = np.stack([faces[i] @ u, faces[i] @ v], -1)
            PF = Polygon(F2)
            if PF.area < A_MIN: continue
            C = [Polygon(np.stack([faces[j] @ u, faces[j] @ v], -1)).buffer(0) for j in mais]
            C = [c for c in C if c.area > A_MIN and c.intersects(PF)]
            if not C: continue
            U = unary_union(C)
            if PF.intersection(U).area < A_MIN: continue
            R = PF.difference(U)
            if R.area < A_MIN: res[int(i)] = None; continue
            tris = []
            for t in shapely.get_parts(shapely.constrained_delaunay_triangles(R)):
                q = np.array(t.exterior.coords)[:3]
                ar = 0.5 * ((q[1, 0] - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (q[1, 1] - q[0, 1]))
                if abs(ar) < 1e-12: continue
                # mesma orientação da face original no plano
                af = 0.5 * ((F2[1, 0] - F2[0, 0]) * (F2[2, 1] - F2[0, 1]) - (F2[2, 0] - F2[0, 0]) * (F2[1, 1] - F2[0, 1]))
                if (ar > 0) != (af > 0): q = q[[0, 2, 1]]
                tris.append([np.clip(bary(p, F2[0], F2[1], F2[2]), -1e-9, 1 + 1e-9) for p in q])
            res[int(i)] = tris
    return res
