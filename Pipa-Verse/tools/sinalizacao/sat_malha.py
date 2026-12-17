# -*- coding: utf-8 -*-
"""
Tesselador próprio de SAT (ACIS 4.00 texto) para os 3DSOLID das placas.

Por que existe: o ezdxf.acis.api.mesh_from_body só converte faces PLANAS com
arestas RETAS. Faces cilíndricas (postes, sapatas, bordas de placas circulares)
e faces planas limitadas por círculos (tampas) são IGNORADAS por ele.
Aqui lemos o SAT direto e tratamos os únicos tipos que aparecem nos 4 arquivos
da Seabra: plane-surface, cone-surface (sempre cilindro), straight-curve e
ellipse-curve (círculos/arcos).
"""
import math
import numpy as np
from ezdxf.math.triangulation import mapbox_earcut_2d

PASSO_ANG = math.radians(15.0)   # passo angular máximo nos arcos (24 lados por volta)
MIN_SEG_CIRC = 12                # mínimo de lados num círculo completo (postes finos)


def _ref(tok):
    return int(tok[1:]) if tok.startswith('$') else None


def ler_registros(sat_linhas):
    """Lista de registros (tokens) do SAT, indexados como $n."""
    # o ezdxf entrega o SAT quebrado em linhas de tamanho fixo (pode cortar um número
    # no meio): junta SEM espaço; os registros terminam em '#'.
    corpo = ''.join(sat_linhas[3:])
    regs = []
    for r in corpo.split('#'):
        r = r.strip()
        if not r or r.startswith('End-of-ACIS'):
            continue
        regs.append(r.split())
    return regs


def _segmentos(ang, raio):
    n_circ = int(math.ceil(2 * math.pi / PASSO_ANG))
    if raio < 0.06:          # postes finos: 12 lados bastam
        n_circ = MIN_SEG_CIRC
    return max(1, int(math.ceil(abs(ang) / (2 * math.pi) * n_circ - 1e-6)))


class Solido:
    def __init__(self, sat_linhas):
        self.r = ler_registros(sat_linhas)
        self.M = np.eye(3); self.T = np.zeros(3); self.s = 1.0
        self.cor_face = {}   # índice da face -> ACI (color-adesk-attrib)
        self.avisos = []
        for t in self.r:
            if t[0] == 'color-adesk-attrib':
                try:
                    self.cor_face[_ref(t[4])] = int(t[5])
                except Exception:
                    pass

    # ---------- geometria básica ----------
    def ponto(self, i):
        t = self.r[i]
        return np.array([float(t[2]), float(t[3]), float(t[4])])

    def vertice(self, i):
        return self.ponto(_ref(self.r[i][3]))

    def amostra_aresta(self, ie):
        """Pontos da aresta no sentido da ARESTA (v1 -> v2)."""
        t = self.r[ie]
        v1, v2 = self.vertice(_ref(t[2])), self.vertice(_ref(t[3]))
        curva = self.r[_ref(t[5])]
        sentido_aresta = t[6] if len(t) > 6 else 'forward'
        if curva[0] == 'straight-curve':
            return [v1, v2]
        if curva[0] == 'ellipse-curve':
            c = np.array(list(map(float, curva[2:5])))
            n = np.array(list(map(float, curva[5:8])))
            maj = np.array(list(map(float, curva[8:11])))
            ratio = float(curva[11])
            a = np.linalg.norm(maj); u = maj / a
            n = n / np.linalg.norm(n); w = np.cross(n, u)

            def ang(p):
                d = p - c
                return math.atan2(np.dot(d, w) / (a * ratio), np.dot(d, u) / a)
            t1, t2 = ang(v1), ang(v2)
            if sentido_aresta == 'forward':
                d = (t2 - t1) % (2 * math.pi)
            else:
                d = -((t1 - t2) % (2 * math.pi))
            if abs(d) < 1e-9 or np.linalg.norm(v1 - v2) < 1e-9:
                d = 2 * math.pi if sentido_aresta == 'forward' else -2 * math.pi
            k = _segmentos(d, a)
            pts = [c + a * math.cos(t1 + d * j / k) * u + a * ratio * math.sin(t1 + d * j / k) * w
                   for j in range(k + 1)]
            pts[0] = v1; pts[-1] = v2
            return pts
        self.avisos.append('curva desconhecida ' + curva[0])
        return [v1, v2]

    def laco(self, il):
        """Polilinha fechada (sem repetir o 1º ponto) de um loop."""
        c0 = _ref(self.r[il][3]); ic = c0; pts = []
        guarda = 0
        while True:
            t = self.r[ic]
            seg = self.amostra_aresta(_ref(t[5]))
            if t[6] == 'reversed':
                seg = seg[::-1]
            pts.extend(seg[:-1])
            ic = _ref(t[2])
            guarda += 1
            if ic == c0 or ic is None or ic < 0 or guarda > 100000:
                break
        return pts

    # ---------- faces ----------
    def malha(self):
        """Lista de (vertices Nx3, triangulos Mx3, aci_da_face ou None)."""
        for t in self.r:   # transformação do corpo
            if t[0] == 'body':
                it = _ref(t[4]) if len(t) > 4 else None
                if it is not None and it >= 0 and self.r[it][0] == 'transform':
                    v = list(map(float, self.r[it][2:15]))
                    self.M = np.array(v[0:9]).reshape(3, 3)
                    self.T = np.array(v[9:12]); self.s = v[12]
                break
        saida = []
        for fi, t in enumerate(self.r):
            if t[0] != 'face':
                continue
            sup = self.r[_ref(t[6])]
            sentido = t[7]
            lacos = []
            il = _ref(t[3])
            while il is not None and il >= 0:
                lacos.append(self.laco(il))
                il = _ref(self.r[il][2])
            lacos = [l for l in lacos if len(l) >= 2]
            if not lacos:
                continue
            try:
                if sup[0] == 'plane-surface':
                    V, F = self._plana(sup, sentido, lacos)
                elif sup[0] == 'cone-surface':
                    V, F = self._cilindro(sup, sentido, lacos)
                else:
                    self.avisos.append('superfície desconhecida ' + sup[0]); continue
            except Exception as ex:   # registra e segue
                self.avisos.append('falha face %d: %r' % (fi, ex)); continue
            if len(F):
                V = (np.asarray(V, dtype=float) @ self.M) * self.s + self.T
                saida.append((V, np.asarray(F, dtype=np.int64), self.cor_face.get(fi)))
        return saida

    def _plana(self, sup, sentido, lacos):
        n = np.array(list(map(float, sup[5:8]))); n /= np.linalg.norm(n)
        if sentido == 'reversed':
            n = -n
        u = np.array(list(map(float, sup[8:11])))
        if np.linalg.norm(u) < 1e-12:
            u = np.cross(n, [1, 0, 0]) if abs(n[0]) < .9 else np.cross(n, [0, 1, 0])
        u = u - np.dot(u, n) * n
        u /= np.linalg.norm(u); w = np.cross(n, u)
        l3s = [l for l in lacos if len(l) >= 3]
        l2 = [[(float(np.dot(p, u)), float(np.dot(p, w))) for p in l] for l in l3s]
        if not l2:
            return [], []

        def area(l):
            return 0.5 * sum(l[i][0] * l[i - 1][1] - l[i - 1][0] * l[i][1] for i in range(len(l)))
        k = max(range(len(l2)), key=lambda i: abs(area(l2[i])))
        ext = l2[k]; furos = [l for i, l in enumerate(l2) if i != k]
        mapa = {}; V = []
        for l, l3 in zip(l2, l3s):
            for p2, p3 in zip(l, l3):
                key = (round(p2[0], 9), round(p2[1], 9))
                if key not in mapa:
                    mapa[key] = len(V); V.append(p3)
        F = []
        for tri in mapbox_earcut_2d(ext, furos):
            idx = [mapa.get((round(p.x, 9), round(p.y, 9))) for p in tri]
            if None in idx or len(set(idx)) < 3:
                continue
            a, b, c = (V[i] for i in idx)
            if np.dot(np.cross(b - a, c - a), n) < 0:
                idx = [idx[0], idx[2], idx[1]]
            F.append(idx)
        return V, F

    def _cilindro(self, sup, sentido, lacos):
        c = np.array(list(map(float, sup[2:5])))
        ax = np.array(list(map(float, sup[5:8]))); ax /= np.linalg.norm(ax)
        maj = np.array(list(map(float, sup[8:11])))
        sinang = float(sup[14])
        if abs(sinang) > 1e-9:
            self.avisos.append('cone não cilíndrico (sin=%g)' % sinang)
        r = np.linalg.norm(maj); u = maj / r; w = np.cross(ax, u)
        # normal do cilindro: para fora do eixo se a face é 'forward' e cos > 0
        # (o token após o raio NÃO inverte a normal — conferido pelo volume das peças)
        fora = (sentido == 'forward')
        if float(sup[15]) < 0:   # cos negativo = cilindro com normal para o eixo
            fora = not fora

        def par(p):
            d = p - c
            return math.atan2(np.dot(d, w), np.dot(d, u)), float(np.dot(d, ax))

        def ponto(th, h):
            return c + h * ax + r * (math.cos(th) * u + math.sin(th) * w)

        # desenrola cada laço em (theta, h)
        desen = []; voltas = []
        for l in lacos:
            th0 = None; acc = []; tot = 0.0
            for p in l + [l[0]]:
                th, h = par(p)
                if th0 is None:
                    cur = th
                else:
                    dd = (th - th0 + math.pi) % (2 * math.pi) - math.pi
                    cur = acc[-1][0] + dd; tot += dd
                acc.append((cur, h)); th0 = th
            desen.append(acc[:-1]); voltas.append(int(round(tot / (2 * math.pi))))

        V, F = [], []
        if any(voltas):
            # faixa de volta completa: tira entre o laço mais baixo e o mais alto
            hs = sorted(float(np.mean([q[1] for q in d])) for d, v in zip(desen, voltas) if v)
            if len(hs) == 1:
                todos = [q[1] for d in desen for q in d]
                hs = [min(todos), max(todos)]
            h1, h2 = hs[0], hs[-1]
            n = _segmentos(2 * math.pi, r)
            for j in range(n):
                th = 2 * math.pi * j / n
                V.append(ponto(th, h1)); V.append(ponto(th, h2))
            for j in range(n):
                a, b = 2 * j, 2 * ((j + 1) % n)
                F += [[a, b, b + 1], [a, b + 1, a + 1]]
            if len(lacos) > 2:
                self.avisos.append('cilindro com laços mistos (aproximado)')
        else:
            # remendo (parede de recorte, borda de placa etc.): Delaunay no espaço (r*theta, h)
            # usando só os pontos da borda (os arcos já vêm amostrados a cada 15°) e descarte
            # dos triângulos fora do laço. NÃO usar earcut aqui: ele cria triângulos longos
            # ligando pontas opostas do arco, que viram "cordas" atravessando a placa.
            from scipy.spatial import Delaunay, QhullError
            from matplotlib.path import Path

            def ar(d):
                return abs(sum(d[k][0] * d[k - 1][1] - d[k - 1][0] * d[k][1] for k in range(len(d))))
            ext_i = max(range(len(desen)), key=lambda i: ar(desen[i]))
            pts = np.array([(q[0] * r, q[1]) for d in desen for q in d])
            if len(pts) < 3:
                return [], []
            try:
                tri = Delaunay(pts)
            except QhullError:
                try:
                    tri = Delaunay(pts, qhull_options='QJ')
                except QhullError:
                    return [], []
            cent = pts[tri.simplices].mean(1)
            dentro = Path(np.array([(q[0] * r, q[1]) for q in desen[ext_i]])).contains_points(cent, radius=1e-12)
            dentro |= Path(np.array([(q[0] * r, q[1]) for q in desen[ext_i]])).contains_points(cent, radius=-1e-12)
            for i, d in enumerate(desen):
                if i != ext_i and len(d) >= 3:
                    dentro &= ~Path(np.array([(q[0] * r, q[1]) for q in d])).contains_points(cent)
            V = [ponto(p[0] / r, p[1]) for p in pts]
            F = [list(s) for s, ok in zip(tri.simplices, dentro) if ok]
        # orientação: normal radial para fora (ou para dentro se o sentido pede)
        V = np.array(V)
        G = []
        for f in F:
            a, b, cc = V[f[0]], V[f[1]], V[f[2]]
            nt = np.cross(b - a, cc - a)
            m = (a + b + cc) / 3 - c
            rad = m - np.dot(m, ax) * ax
            if (np.dot(nt, rad) > 0) != fora:
                f = [f[0], f[2], f[1]]
            G.append(f)
        return V, G
