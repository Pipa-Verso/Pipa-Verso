# Copia do detector do T03 com face_min (o T03 so olhava faces >= 1 cm2; aqui o final confere TODA face).
# Detector de faces coplanares sobrepostas (z-fighting) em faces voltadas para cima (telhados/lajes).
import numpy as np
from collections import defaultdict

def area2(p):
    x, y = p[:, 0], p[:, 1]
    return 0.5 * abs(np.dot(x, np.roll(y, -1)) - np.dot(y, np.roll(x, -1)))

def recorta(poly, clip):
    # Sutherland-Hodgman: poly e clip convexos (2D), clip em sentido anti-horário
    out = poly
    n = len(clip)
    for i in range(n):
        a, b = clip[i], clip[(i+1) % n]
        inp = out; out = []
        if not len(inp): break
        def dentro(p): return (b[0]-a[0])*(p[1]-a[1]) - (b[1]-a[1])*(p[0]-a[0]) >= -1e-9
        s = inp[-1]
        for e in inp:
            if dentro(e):
                if not dentro(s): out.append(inter(s, e, a, b))
                out.append(e)
            elif dentro(s): out.append(inter(s, e, a, b))
            s = e
    return np.array(out) if len(out) >= 3 else None

def inter(p, q, a, b):
    d1 = q - p; d2 = b - a
    den = d1[0]*d2[1] - d1[1]*d2[0]
    if abs(den) < 1e-15: return q
    t = ((a[0]-p[0])*d2[1] - (a[1]-p[1])*d2[0]) / den
    return p + t*d1

def ccw(t):
    a, b, c = t
    if (b[0]-a[0])*(c[1]-a[1]) - (b[1]-a[1])*(c[0]-a[0]) < 0: return np.array([a, c, b])
    return t

def achar(tris, dono, ny_min=0.9, tol_d=0.012, celula=2.0, area_min=0.01, face_min=1e-4):
    """tris: (N,3,3) mundo; dono: (N,) int. Devolve lista de (i, j, area_sobreposta)."""
    e1 = tris[:, 1] - tris[:, 0]; e2 = tris[:, 2] - tris[:, 0]
    n = np.cross(e1, e2); a = np.linalg.norm(n, axis=1)
    ok = a > 1e-8
    nn = np.zeros_like(n); nn[ok] = n[ok] / a[ok, None]
    sel = np.where(ok & (nn[:, 1] > ny_min) & (a * 0.5 > face_min))[0]
    pares = []
    # altura do plano no centro do triângulo; plano agrupado por inclinação (nx,nz) e altura
    grade = defaultdict(list)
    for i in sel:
        t = tris[i]
        lo = t[:, [0, 2]].min(0); hi = t[:, [0, 2]].max(0)
        for gx in range(int(np.floor(lo[0]/celula)), int(np.floor(hi[0]/celula)) + 1):
            for gz in range(int(np.floor(lo[1]/celula)), int(np.floor(hi[1]/celula)) + 1):
                grade[(gx, gz)].append(i)
    vistos = set()
    P2 = tris[:, :, [0, 2]]
    for cel, lst in grade.items():
        if len(lst) < 2: continue
        L = np.array(lst)
        for k in range(len(L)):
            i = L[k]
            # candidatos: normal parecida e mesmo plano (distância do centro de j ao plano de i)
            J = L[k+1:]
            if not len(J): continue
            dn = np.abs(nn[J] - nn[i]).max(1) < 0.02
            cj = tris[J].mean(1)
            dist = np.abs((cj - tris[i, 0]) @ nn[i])
            J = J[dn & (dist < tol_d)]
            for j in J:
                key = (min(i, j), max(i, j))
                if key in vistos: continue
                vistos.add(key)
                # caixa
                if (P2[i].min(0) > P2[j].max(0)).any() or (P2[j].min(0) > P2[i].max(0)).any(): continue
                r = recorta(list(ccw(P2[i])), ccw(P2[j]))
                if r is None: continue
                ar = area2(r) / max(nn[i, 1], 0.3)   # área real no plano
                if ar >= area_min: pares.append((int(i), int(j), float(ar)))
    return pares, nn, a * 0.5
