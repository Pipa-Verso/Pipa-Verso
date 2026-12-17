"""Pedido 11/12 item 9 — linha da guia nova da esquina da img07 (12/12).
A linha é desenhada, não remendada: reta x = X0 (a guia reta vizinha) -> filete SW (círculo tangente à reta na ponta sul e ao círculo
grande) -> círculo grande do retorno (ajustado por mínimos quadrados à guia atual, sem os dentes) -> filete NW -> reta x = X0 na ponta
norte. Continuidade de tangente nas 4 junções. Amostrada com cordas de no máximo PASSO m."""
import math, numpy as np
PASSO = 0.25

def pontos_guia(M):
    """Topo (y > 0,1) das faces verticais de guia (Meio_fio) na esquina."""
    pts = {}
    for nome in ('Calcadas', 'Calcada_quadra_20', 'Calcada_quadra_21', 'Calcada_quadra_25'):
        mats = M[nome]['mats']
        for s, i, d in M[nome]['tris']:
            if not mats[s].startswith('Meio_fio'): continue
            n = np.cross(d[1, :3] - d[0, :3], d[2, :3] - d[0, :3]); L = np.linalg.norm(n)
            if L < 1e-9 or abs(n[1]) / L > 0.1: continue
            for p in d:
                if p[1] > 0.1 and 262 < p[0] < 292 and 462 < p[2] < 496: pts[(round(p[0], 4), round(p[2], 4))] = 1
    return np.array(list(pts.keys()))

def circulo(A):
    cx, cz, R = 277.62, 479.40, 8.05
    for _ in range(40):
        d = np.hypot(A[:, 0] - cx, A[:, 1] - cz) - R; m = (abs(d) < 0.05) & (A[:, 0] > 275.7)
        x, z = A[m, 0], A[m, 1]; s = np.linalg.lstsq(np.c_[2 * x, 2 * z, np.ones(len(x))], x * x + z * z, rcond=None)[0]
        cx, cz = s[0], s[1]; R = math.sqrt(s[2] + cx * cx + cz * cz)
    return cx, cz, R, int(m.sum())

def montar(X0, Z1, Z2, cx, cz, R):
    """Devolve (pts Nx2, tangentes Nx2, partes) da ponta sul (X0,Z1) à ponta norte (X0,Z2)."""
    Cb = np.array([cx, cz]); partes = []
    def filete(Zt):
        a = cx - X0; b = cz - Zt; r = (a * a + b * b - R * R) / (2 * (a + R)); Cf = np.array([X0 + r, Zt]); u = (Cb - Cf) / np.linalg.norm(Cb - Cf)
        return r, Cf, Cf + r * u
    r1, C1, T1 = filete(Z1); r2, C2, T2 = filete(Z2)
    def arco(C, r, a0, a1):   # a0 -> a1 (sentido dado pelo sinal)
        n = max(1, math.ceil(abs(a1 - a0) * r / PASSO * 1.0000001)); a = np.linspace(a0, a1, n + 1); sg = 1 if a1 > a0 else -1
        P = np.c_[C[0] + r * np.cos(a), C[1] + r * np.sin(a)]; T = sg * np.c_[-np.sin(a), np.cos(a)]
        return P, T
    p1, t1 = arco(C1, r1, math.pi, math.atan2(T1[1] - C1[1], T1[0] - C1[0]))
    p2, t2 = arco(Cb, R, math.atan2(T1[1] - cz, T1[0] - cx), math.atan2(T2[1] - cz, T2[0] - cx))
    p3, t3 = arco(C2, r2, math.atan2(T2[1] - C2[1], T2[0] - C2[0]), -math.pi)
    p1[0] = (X0, Z1); p3[-1] = (X0, Z2)
    P = np.vstack([p1, p2[1:], p3[1:]]); T = np.vstack([t1, t2[1:], t3[1:]])
    info = dict(X0=X0, Z1=Z1, Z2=Z2, C=[cx, cz], R=R, filete_SW=dict(r=r1, C=C1.tolist(), T=T1.tolist(), n=len(p1) - 1),
                circulo=dict(n=len(p2) - 1), filete_NW=dict(r=r2, C=C2.tolist(), T=T2.tolist(), n=len(p3) - 1),
                juncao_SW=float(np.linalg.norm(p1[-1] - p2[0])), juncao_NW=float(np.linalg.norm(p2[-1] - p3[0])))
    return P, T, info
