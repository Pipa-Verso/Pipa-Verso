# -*- coding: utf-8 -*-
# Cenário de caixas (AABB) com as mesmas consultas que o código usa no Unity: Linecast, SphereCast, CheckSphere.
import numpy as np
BIG = 1e3

class Cena:
    def __init__(self, caixas):
        self.mn = np.array([c[0] for c in caixas], float); self.mx = np.array([c[1] for c in caixas], float)

    def linecast(self, A, B):
        """A, B: (N,3). Devolve hit (N,), ponto (N,3), normal (N,3), t (N,). Começo dentro de uma caixa não bate nela (como no Unity)."""
        A = np.atleast_2d(np.asarray(A, float)); B = np.atleast_2d(np.asarray(B, float))
        if len(A) == 1 and len(B) > 1: A = np.repeat(A, len(B), 0)
        N = len(B); D = B - A
        best = np.full(N, np.inf); nrm = np.zeros((N, 3))
        for mn, mx in zip(self.mn, self.mx):
            with np.errstate(divide="ignore", invalid="ignore"):
                t1 = (mn - A) / D; t2 = (mx - A) / D
            par = np.abs(D) < 1e-12
            fora_par = par & ((A < mn) | (A > mx))
            t1 = np.where(par, -np.inf, t1); t2 = np.where(par, np.inf, t2)
            tn = np.minimum(t1, t2); tf = np.maximum(t1, t2)
            te = tn.max(1); ts = tf.min(1); ax = tn.argmax(1)
            dentro = np.all((A > mn) & (A < mx), 1)
            ok = (te <= ts) & (te >= 0) & (te <= 1) & ~dentro & ~fora_par.any(1) & (te < best)
            if not ok.any(): continue
            n = np.zeros((N, 3)); n[np.arange(N), ax] = -np.sign(D[np.arange(N), ax])
            best = np.where(ok, te, best); nrm = np.where(ok[:, None], n, nrm)
        hit = np.isfinite(best); t = np.where(hit, best, 1.0)
        return hit, A + D * t[:, None], nrm, t

    def linecast1(self, a, b):
        h, p, n, t = self.linecast(a[None], b[None])
        return (p[0], n[0], t[0] * np.linalg.norm(b - a)) if h[0] else None

    def dist(self, P):
        """distância de cada ponto à caixa mais perto (0 = dentro)."""
        P = np.atleast_2d(P); d = np.full(len(P), np.inf)
        for mn, mx in zip(self.mn, self.mx):
            q = np.maximum(np.maximum(mn - P, P - mx), 0); d = np.minimum(d, np.linalg.norm(q, axis=1))
        return d

    def checksphere(self, p, r): return self.dist(p[None])[0] < r

    def dentro(self, P):
        """profundidade (m) de cada ponto dentro da caixa em que está (distância até a face mais perto); 0 = fora."""
        P = np.atleast_2d(P); d = np.zeros(len(P))
        for mn, mx in zip(self.mn, self.mx):
            q = np.minimum(P - mn, mx - P).min(1); d = np.maximum(d, np.where(q > 0, q, 0))
        return d

    def spherecast(self, o, r, dirv, ln):
        """esfera de raio r de o, direção dirv, até ln: caixa engordada de r; a que já toca a esfera no começo é ignorada (Unity)."""
        best = None
        for mn, mx in zip(self.mn, self.mx):
            c = Cena([(mn - r, mx + r)])
            if np.all((o > mn - r) & (o < mx + r)): continue
            h = c.linecast1(o, o + dirv * ln)
            if h is not None and (best is None or h[2] < best[2]): best = h
        return best   # (ponto do centro, normal, distância)

def penetracao(cena, O, V):
    """A conta da prova (t26_teste.cs Pen): raio de O até o vértice V; se bate antes, prof = (ponto − V)·normal; só conta se V está DENTRO."""
    hit, pt, n, t = cena.linecast(O, V)
    prof = np.einsum("ij,ij->i", pt - V, n)
    return np.where(hit & (prof > 0) & (cena.dentro(V) > 0), prof, 0.0)

def fib(n):
    i = np.arange(n); y = 1 - 2 * (i + .5) / n; r = np.sqrt(np.maximum(0, 1 - y * y)); a = np.pi * (3 - 5 ** .5) * i
    c26 = np.array([(x, y_, z) for x in (-1, 0, 1) for y_ in (-1, 0, 1) for z in (-1, 0, 1) if (x, y_, z) != (0, 0, 0)], float)
    return np.r_[np.c_[np.cos(a) * r, y, np.sin(a) * r], c26 / np.linalg.norm(c26, axis=1)[:, None]]

def eixo_angulo(ax, graus):
    ax = ax / np.linalg.norm(ax); a = np.radians(graus); K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]])
    return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K

def de_para(a, b):
    """Quaternion.FromToRotation como matriz."""
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); c = float(a @ b)
    if c > 1 - 1e-12: return np.eye(3)
    if c < -1 + 1e-9:
        o = np.cross(a, [1, 0, 0]); o = o if o @ o > 1e-6 else np.cross(a, [0, 1, 0])
        return eixo_angulo(o, 180)
    return eixo_angulo(np.cross(a, b), np.degrees(np.arccos(np.clip(c, -1, 1))))

def proj_plano(v, n): return v - n * (v @ n)
