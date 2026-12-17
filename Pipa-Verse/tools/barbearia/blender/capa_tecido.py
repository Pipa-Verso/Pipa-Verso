# 20/10/2026 — Capa de barbeiro em TEMPO REAL para QUALQUER avatar/roupa (protótipo exato do CapaBarbeiroTecido.cs).
# Mesmo método da capa APROVADA em 06/10 (barbearia_toalha_APROVADA_2026-10-06.py), só que medido na malha REAL do avatar
# vestido (corpo + roupas) e da cadeira, no momento em que ele senta — nada gravado de outro corpo:
#  1) gola: faixa de neoprene medida no pescoço (72 gomos, 5 alturas, espelhada e suavizada), 3 mm fora da pele;
#  2) capa retangular (3,5 x ombros; frente = pescoço->joelho + 0,25 m; costas 0,40 m), malha radial 36->72->144, 40 anéis;
#  3) forma vestida: em cada uma das 144 direções o relevo (topo da malha numa faixa de +-4 cm) e o contorno convexo de cima,
#     15 mm acima; depois do último apoio cai na vertical, empurrada para fora do que for mais largo embaixo (joelho, canela,
#     braço da cadeira); comprimento de cada linha = o do retângulo plano (nada estica);
#  4) tecido (PBD, 4 subpassos/quadro): pala e peito presos à forma vestida (z > -0,28 m da gola), transição até -0,38,
#     resto com mola 0,5 de volta à forma + gravidade; não estica além do plano (compressão fraca = pregas);
#     colisão com a malha deformada do corpo+roupas (atrito 0,2) e da cadeira (atrito alto), espessura 6 mm.
# Tudo em coordenadas do ponto "cena" da cadeira, eixos do Unity (x dir, y cima, z frente).
import math, numpy as np

P = dict(GOMOS=72, NR=40, NB=144, IT=3, IT2=10, LARG_X=3.5, FRENTE_EXTRA=0.25, TRAS=0.40,
         PS=0.005, SMAX=1.3, LAT=0.04, ACIMA=0.015, AMOSTRA=0.004,
         ZPIN=-0.28, ZSOLTO=-0.38, MOLA=0.5, PALA=0.10, PALA_SOLTA=0.20,
         SUB=4, ITER=8, G=9.81, AR=0.985, ESP=0.006, ATRITO_CORPO=0.2, ATRITO_CADEIRA=0.9,
         COMPRESSAO=0.05, KMOLA=0.06)


def amostrar(V, T, passo):
    """Pontos na superfície dos triângulos, no máximo 'passo' entre vizinhos (relevo sem buracos entre vértices)."""
    A, B, C = V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]
    L = np.maximum(np.maximum(np.linalg.norm(B - A, axis=1), np.linalg.norm(C - B, axis=1)), np.linalg.norm(A - C, axis=1))
    n = np.clip(np.ceil(L / passo).astype(int), 1, 60)
    out = [A, B, C]
    for k in np.unique(n):
        sel = n == k
        if k <= 1: continue
        ii, jj = np.meshgrid(np.arange(k + 1), np.arange(k + 1), indexing="ij"); m = ii + jj <= k
        u = ii[m] / k; v = jj[m] / k; w = 1 - u - v
        a, b, c = A[sel], B[sel], C[sel]
        out.append((a[:, None, :] * w[None, :, None] + b[:, None, :] * u[None, :, None] + c[:, None, :] * v[None, :, None]).reshape(-1, 3))
    return np.concatenate(out)


class Capa:
    def __init__(self, nuvem, ossos, p=None):
        """nuvem: pontos (N,3) da superfície do corpo+roupas+cadeira na pose em que senta.
        ossos: dict Neck, Head, LeftArm, RightArm, LeftUpLeg, RightUpLeg, LeftLeg, RightLeg -> posição (3,)."""
        self.p = p = dict(P, **(p or {}))
        self.relat = {}
        NB, NT = np.array(ossos["Neck"], float), np.array(ossos["Head"], float)
        self.NB, self.NT = NB, NT
        def eixo(y): return NB + (NT - NB) * ((y - NB[1]) / (NT[1] - NB[1]))
        GOM = p["GOMOS"]
        # ---------- 1) gola medida no pescoço (raio da superfície mais externa em cada gomo, em cada altura)
        def anel(y):
            e = eixo(y); s = nuvem[np.abs(nuvem[:, 1] - y) < 0.004]
            d = s[:, [0, 2]] - e[[0, 2]]; r = np.hypot(d[:, 0], d[:, 1]); a = np.arctan2(d[:, 1], d[:, 0])
            perto = r < 0.12; r, a = r[perto], a[perto]
            rr = np.full(36, np.nan)
            b = ((a % (2 * np.pi)) / (2 * np.pi) * 36).astype(int) % 36
            for k in range(36):
                if np.any(b == k): rr[k] = r[b == k].max()
            if np.isnan(rr).any(): return None
            x = (np.arange(GOM) / GOM) * 36; k0 = np.floor(x).astype(int) % 36; t = x - np.floor(x)
            return rr[k0] * (1 - t) + rr[(k0 + 1) % 36] * t
        def so_pescoco(rr): return rr is not None and np.all(rr < 0.06)
        z0 = NB[1]
        for _ in range(40):
            if so_pescoco(anel(z0)): break
            z0 += 0.003
        ALT = 0.035
        while ALT > 0.02 and not so_pescoco(anel(z0 + ALT)): ALT -= 0.005
        NIV = [ALT * f for f in (0, 0.25, 0.5, 0.75, 1.0)]
        RAW = [anel(z0 + h) for h in NIV]
        RAW = [r if r is not None else RAW[1] for r in RAW]
        self.centro = centro = eixo(z0 + NIV[1])
        self.relat["gola"] = "base %.0f mm acima do osso do pescoço, altura %.1f cm, raio %.1f a %.1f cm" % (
            (z0 - NB[1]) * 1000, ALT * 100, min(r.min() for r in RAW) * 100, max(r.max() for r in RAW) * 100)
        # frente = direção das coxas; lateral perpendicular (plano xz)
        FR = (np.array(ossos["LeftLeg"]) + np.array(ossos["RightLeg"]) - np.array(ossos["LeftUpLeg"]) - np.array(ossos["RightUpLeg"]))[[0, 2]]
        FR /= np.linalg.norm(FR); LAT = np.array([FR[1], -FR[0]])
        OMBROS = np.linalg.norm(np.array(ossos["LeftArm"]) - np.array(ossos["RightArm"]))
        JOELHO = np.linalg.norm((np.array(ossos["LeftLeg"]) + np.array(ossos["RightLeg"])) / 2 - centro)
        LARG, FRENTE, TRAS = p["LARG_X"] * OMBROS, JOELHO + p["FRENTE_EXTRA"], p["TRAS"]
        self.relat["capa"] = "ombros %.2f m -> largura %.2f m; frente %.2f m; costas %.2f m" % (OMBROS, LARG, FRENTE, TRAS)
        phi = math.atan2(FR[1], FR[0])
        def gomo(a): return int(round((a % (2 * math.pi)) / (2 * math.pi) * GOM)) % GOM
        def ajeita(rr):
            rr = np.array([max(rr[k], rr[gomo(2 * phi - 2 * math.pi * k / GOM)]) for k in range(GOM)])
            return np.array([max(rr[k], np.mean([rr[(k + j) % GOM] for j in range(-2, 3)])) for k in range(GOM)])
        AN = [ajeita(r) for r in RAW]
        # malha da gola (5 anéis x 72), 3 mm fora da pele
        gv = []
        for h, rr in zip(NIV, AN):
            e = eixo(z0 + h)
            for k in range(GOM):
                a = 2 * math.pi * k / GOM
                gv.append([e[0] + math.cos(a) * (rr[k] + 0.003), e[1], e[2] + math.sin(a) * (rr[k] + 0.003)])
        self.gola_v = np.array(gv)
        gt = []
        for i in range(4):
            for k in range(GOM):
                a, b, c, d = i * GOM + k, i * GOM + (k + 1) % GOM, (i + 1) * GOM + (k + 1) % GOM, (i + 1) * GOM + k
                gt += [[a, b, c], [a, c, d]]
        self.gola_t = np.array(gt)
        # ---------- 2) capa plana radial
        INTERNO = AN[1] + 0.0015
        def r_interno(a):
            x = (a % (2 * math.pi)) / (2 * math.pi) * GOM; k = int(x) % GOM; t = x - int(x)
            return INTERNO[k] * (1 - t) + INTERNO[(k + 1) % GOM] * t
        cantos = [LAT * (LARG / 2) + FR * FRENTE, LAT * (-LARG / 2) + FR * FRENTE, LAT * (-LARG / 2) - FR * TRAS, LAT * (LARG / 2) - FR * TRAS]
        lados = [(cantos[j], cantos[(j + 1) % 4]) for j in range(4)]
        per = sum(np.linalg.norm(b - a) for a, b in lados)
        def no_contorno(t):
            s_ = t * per
            for a, b in lados:
                L_ = np.linalg.norm(b - a)
                if s_ <= L_: return a + (b - a) * (s_ / L_)
                s_ -= L_
            return lados[-1][1]
        NR, NBB, IT, IT2 = p["NR"], p["NB"], p["IT"], p["IT2"]
        c0 = math.atan2(cantos[0][1], cantos[0][0])
        BORDA = [no_contorno(j / NBB) for j in range(NBB)]
        BORDA.sort(key=lambda q: (math.atan2(q[1], q[0]) - c0) % (2 * math.pi))
        ANG = [math.atan2(q[1], q[0]) for q in BORDA]
        def n_do_anel(i): return 36 if i < IT else (72 if i < IT2 else NBB)
        idx, anel_de, plano = [], [], []
        for i in range(NR + 1):
            n = n_do_anel(i); linha = []
            for k in range(n):
                j = k * (NBB // n); a = ANG[j]; d = np.array([math.cos(a), math.sin(a)])
                q = d * r_interno(a) * (1 - i / NR) + BORDA[j] * (i / NR)
                linha.append(len(plano)); plano.append([q[0], 0.0, q[1]]); anel_de.append((i, j))
            idx.append(linha)
        tri = []
        for i in range(NR):
            A, B = idx[i], idx[i + 1]; n = len(A)
            if len(A) == len(B):
                for k in range(n): tri += [[A[k], A[(k + 1) % n], B[(k + 1) % n]], [A[k], B[(k + 1) % n], B[k]]]
            else:
                for k in range(n):
                    a_, b_ = A[k], A[(k + 1) % n]; c_, d_, e_ = B[2 * k], B[2 * k + 1], B[(2 * k + 2) % len(B)]
                    tri += [[a_, d_, c_], [a_, b_, e_], [a_, e_, d_]]
        self.tri = np.array(tri); self.anel_de = anel_de; self.aneis = idx
        self.plano = np.array(plano)
        self.uv = np.array([[k / len(idx[i]), i / NR] for i, linha in enumerate(idx) for k in range(len(linha))])
        # ---------- 3) forma vestida (relevo medido nos pontos da malha)
        d = nuvem - centro
        sel = d[:, 1] < -0.003
        dh = d[sel][:, [0, 2]]; dy = d[sel][:, 1]
        r = np.hypot(dh[:, 0], dh[:, 1]); th = np.arctan2(dh[:, 1], dh[:, 0])
        PS, NS = p["PS"], int(p["SMAX"] / p["PS"]); LATW = p["LAT"]
        NZ = 121
        topo = np.full((NBB, NS), -np.inf); fora = np.full((NBB, NZ + 200), -np.inf)
        for j in range(NBB):
            a = ANG[j]; u = np.array([math.cos(a), math.sin(a)])
            s = dh @ u; lat = dh @ np.array([-u[1], u[0]])
            ok = (np.abs(lat) <= LATW) & (s > 0)
            b = (s[ok] / PS).astype(int); y = dy[ok]; m = b < NS
            np.maximum.at(topo[j], b[m], y[m])
            self._fora_s, self._fora_y = None, None
            # para a queda: s mais externo em cada altura (1 cm), só pelo que está até 4 cm de lado
            zb = np.round(-y / 0.01).astype(int)
            mz = (zb >= 0) & (zb < fora.shape[1])
            np.maximum.at(fora[j], zb[mz], s[ok][mz])
        caminho = {}
        for j in range(NBB):
            a = ANG[j]; r0 = r_interno(a)
            apoios = [((b + 0.5) * PS, topo[j, b] + p["ACIMA"]) for b in range(NS) if np.isfinite(topo[j, b]) and (b + 0.5) * PS > r0 + 0.003]
            cam = [(r0, 0.0)]
            for q in apoios:
                while len(cam) >= 2:
                    (ax, ay), (bx, by) = cam[-2], cam[-1]
                    if (bx - ax) * (q[1] - ay) - (by - ay) * (q[0] - ax) >= 0: cam.pop()
                    else: break
                cam.append(q)
            s_cai, z_cai = cam[-1]
            for k in range(1, 121):
                zz = z_cai - 0.01 * k
                zb = int(round(-zz / 0.01))
                f = max(fora[j, zb - 1:zb + 2].max() if 0 < zb < fora.shape[1] - 1 else -np.inf, -np.inf)
                if np.isfinite(f) and f + p["ACIMA"] > s_cai: s_cai = f + p["ACIMA"]
                cam.append((s_cai, zz))
            cam.append((cam[-1][0], -5.0))
            acum = [0.0]
            for (s1, z1), (s2, z2) in zip(cam, cam[1:]): acum.append(acum[-1] + math.hypot(s2 - s1, z2 - z1))
            caminho[j] = (np.array(cam), np.array(acum))
        forma = np.zeros((len(plano), 3)); self.l = np.zeros(len(plano))
        for vi, (i, j) in enumerate(anel_de):
            a = ANG[j]; dd = np.array([math.cos(a), math.sin(a)])
            L = np.linalg.norm(BORDA[j] - dd * r_interno(a)); l = L * i / NR
            cam, acum = caminho[j]; n_ = int(np.searchsorted(acum, l)); n_ = min(max(n_, 1), len(cam) - 1)
            t = (l - acum[n_ - 1]) / max(acum[n_] - acum[n_ - 1], 1e-9)
            s_ = cam[n_ - 1][0] + (cam[n_][0] - cam[n_ - 1][0]) * t; z = cam[n_ - 1][1] + (cam[n_][1] - cam[n_ - 1][1]) * t
            forma[vi] = [centro[0] + dd[0] * s_, centro[1] + z, centro[2] + dd[1] * s_]; self.l[vi] = l
        for i, linha in enumerate(idx):
            if i <= 1: continue
            ids = np.array(linha)
            for _ in range(4):
                ps_ = forma[ids].copy(); forma[ids] = ps_ * 0.5 + (np.roll(ps_, 1, 0) + np.roll(ps_, -1, 0)) * 0.25
        self.forma = forma
        # peso de pino (1 = preso na forma vestida), como na capa aprovada
        w = np.zeros(len(plano))
        for vi, (i, j) in enumerate(anel_de):
            l = self.l[vi]
            ww = 1.0 if l < p["PALA"] else max(p["MOLA"], 1.0 - (l - p["PALA"]) / (p["PALA_SOLTA"] - p["PALA"]) * (1.0 - p["MOLA"]))
            zc = forma[vi, 1] - centro[1]
            if zc > p["ZPIN"]: ww = 1.0
            elif zc > p["ZSOLTO"]: ww = max(ww, p["MOLA"] + (zc - p["ZSOLTO"]) / (p["ZPIN"] - p["ZSOLTO"]) * (1.0 - p["MOLA"]))
            if i <= 1: ww = 1.0
            w[vi] = ww
        self.peso = w
        # restrições: arestas da malha + "dobra" (2 anéis no mesmo raio), repouso = capa PLANA (nada estica além do pano)
        ar = set()
        for t_ in self.tri:
            for a_, b_ in ((t_[0], t_[1]), (t_[1], t_[2]), (t_[2], t_[0])): ar.add((min(a_, b_), max(a_, b_)))
        self.ar = np.array(sorted(ar)); self.ar_l = np.linalg.norm(self.plano[self.ar[:, 0]] - self.plano[self.ar[:, 1]], axis=1)
        dob = []
        for i in range(IT2, NR - 1):
            for k in range(NBB): dob.append((idx[i][k], idx[i + 2][k]))
        self.dob = np.array(dob); self.dob_l = np.linalg.norm(self.plano[self.dob[:, 0]] - self.plano[self.dob[:, 1]], axis=1)
        self.X = forma.copy(); self.Xp = forma.copy()

    # ------------------------------------------------------------- tecido
    def passo(self, alvo_preso, colidir, dt=1 / 30):
        """alvo_preso: forma vestida no quadro (presa ao pescoço). colidir(X, Xp) -> (X corrigido) com atrito."""
        p = self.p; h = dt / p["SUB"]; w = self.peso
        livre = w < 0.999
        for _ in range(p["SUB"]):
            V = (self.X - self.Xp) * p["AR"]
            self.Xp = self.X.copy()
            self.X = self.X + V; self.X[:, 1] -= p["G"] * h * h
            # mola de volta à forma vestida (peso do pino)
            k = np.where(livre, w * p["KMOLA"], 1.0)[:, None]
            self.X += (alvo_preso - self.X) * k
            for _ in range(p["ITER"]):
                for E, L, kc in ((self.ar, self.ar_l, p["COMPRESSAO"]), (self.dob, self.dob_l, 0.02)):
                    a, b = E[:, 0], E[:, 1]
                    D = self.X[b] - self.X[a]; n = np.linalg.norm(D, axis=1) + 1e-12
                    c = (n - L) / n; c = np.where(c > 0, c, c * kc)
                    wa = livre[a].astype(float); wb = livre[b].astype(float); s = wa + wb
                    s[s == 0] = 1
                    corr = D * (c / s)[:, None]
                    acc = np.zeros_like(self.X); cnt = np.zeros(len(self.X))
                    np.add.at(acc, a, corr * wa[:, None]); np.add.at(acc, b, -corr * wb[:, None])
                    np.add.at(cnt, a, wa); np.add.at(cnt, b, wb)
                    self.X += acc / np.maximum(cnt, 1)[:, None] * 1.0
                self.X[~livre] = alvo_preso[~livre]
            self.X = colidir(self.X, self.Xp, livre)
            self.X[~livre] = alvo_preso[~livre]
        return self.X
