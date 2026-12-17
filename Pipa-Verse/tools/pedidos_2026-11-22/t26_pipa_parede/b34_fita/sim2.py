# -*- coding: utf-8 -*-
# T26 b34 — sim2.py: SIMULADOR FIEL do pouso da rabiola caída, sobre a coleta do jogo original (b33c_b32_coleta.txt).
# Não toca no projeto: só lê a coleta e grava a saída nesta pasta.
#
#   python sim2.py                 roda todas as regras nos 16 casos e imprime a tabela (grava sim2_saida.txt e sim2_ossos_<regra>.csv)
#   python sim2.py --regra R2      só uma regra
#   python sim2.py --coleta ARQ    outra coleta
#
# O QUE É FIEL
#   - a pele: skinning linear com os pesos gravados, v = soma peso · (osso.p + R(osso.q) · (escala · d)); a coleta mediu esta
#     fórmula contra o BakeMesh do Unity: 0,0 mm;
#   - TODAS as malhas da cauda entram juntas na mesma pose (o b32/sim.py simulava cada malha sozinha — ver PROVA.txt, item 1):
#       malha 0 = a LINHA com os nós (raio <= 8 mm), malha 1 = os LAÇOS de papel (raio 140 mm), malhas 2..5 = LOD1 e LOD2;
#   - a MEDIDA é a do teste (t26_teste.cs do b33, linhas 436–460): por osso c00_01… com chão a <= 0,3 m embaixo, a folga é a menor
#     distância ao chão dos vértices em que ele é o osso de maior peso NA PRIMEIRA MALHA QUE TEM O OSSO (feito.Add(nm): a LINHA);
#     DENTRO (< −1 mm) não conta; "conta A" = % com folga <= 8 mm. A penetração é de TODOS os vértices de todas as malhas.
#     Sai também a "conta A-pele": a mesma conta com os vértices de TODAS as malhas do LOD0 (linha + laços).
# O LIMITE DO CHÃO
#   - superfícies = só o que foi gravado: o apoio embaixo de cada osso, as 9 amostras em volta dele (raio para baixo, de 9 em 9 cm)
#     e as 540 faces ao lado. Cada amostra que bateu vale como PLANO FINITO: o plano dela (ponto + normal) só responde por um ponto
#     a menos de 10 cm dela na horizontal e a mais próxima ganha; amostra que NÃO bateu = "aqui o chão acabou" (beira) quando é a
#     mais próxima. Face ao lado = disco de 12 cm em volta do ponto gravado. Resolução real: 9 cm. Degrau/quina mais fino que
#     isso, objeto solto, e a MALHA DESENHADA não existem aqui.
#   - a cadeia anda no máximo alguns cm para o lado ao pousar; fora da nuvem de amostras o simulador diz "sem chão" (não inventa).
import io, os, sys, math
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
COLETA = os.path.join(AQUI, "..", "..", "rodada_b33_resultados", "b33c_b32_coleta.txt")
ALVO = 0.003; LIMITE = 0.008; ALCANCE = 0.30; RAIO_AM = 0.10; RAIO_LADO = 0.12; TOL_CIMA = 0.10
VOLTAS = 24; FIM = 0.0003


# ---------------------------------------------------------------- contas
def qmat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def eixo_ang(e, ang):
    e = e / max(np.linalg.norm(e), 1e-12); c = math.cos(ang); s = math.sin(ang); x, y, z = e
    return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s, x * z * (1 - c) + y * s],
                     [y * x * (1 - c) + z * s, c + y * y * (1 - c), y * z * (1 - c) - x * s],
                     [z * x * (1 - c) - y * s, z * y * (1 - c) + x * s, c + z * z * (1 - c)]])


def de_para(a, b):
    """Menor rotação que leva a direção a na direção b (matriz)."""
    a = a / max(np.linalg.norm(a), 1e-12); b = b / max(np.linalg.norm(b), 1e-12)
    v = np.cross(a, b); s = np.linalg.norm(v); c = float(np.dot(a, b))
    if s < 1e-9:
        if c > 0: return np.eye(3)
        o = np.cross(a, np.array([1.0, 0, 0]));
        if np.linalg.norm(o) < 1e-6: o = np.cross(a, np.array([0, 0, 1.0]))
        return eixo_ang(o, math.pi)
    return eixo_ang(v / s, math.atan2(s, c))


# ---------------------------------------------------------------- leitura
def ler(arq):
    malhas = []; pele = {}; casos = {}
    for l in io.open(arq, encoding="utf-8", errors="replace"):
        c = l.rstrip("\r\n").split(";"); t = c[0]
        if t == "PELE": malhas.append(c[1]); pele[c[1]] = []
        elif t == "V":
            n = int(c[3]); inf = []
            for j in range(n):
                o = 4 + 5 * j; inf.append((int(c[o]), float(c[o + 1]), (float(c[o + 2]), float(c[o + 3]), float(c[o + 4]))))
            pele[c[1]].append(inf)
        elif t == "CASO": casos.setdefault(c[1], {})[int(c[2])] = dict(malha=c[3], ossos={}, am=[], lados=[])
        elif t == "OSSO":
            f = [float(x) for x in c[5:22]]; k = casos[c[1]][int(c[2])]
            k["ossos"][int(c[3])] = dict(nome=c[4], p=np.array(f[0:3]), q=tuple(f[3:7]), s=np.array(f[7:10]))
            if c[15] == "1": k["am"].append((True, f[11:14], f[14:17]))
        elif t == "AMOSTRA":
            hit = c[8] == "1"; k = casos[c[1]][int(c[2])]
            k["am"].append((hit, [float(x) for x in (c[9:12] if hit else c[5:8])], [float(x) for x in c[12:15]] if hit else [0, 1, 0]))
        elif t == "LADO":
            f = [float(x) for x in c[5:11]]; casos[c[1]][int(c[2])]["lados"].append((f[0:3], f[3:6]))
    return malhas, pele, casos


class Malha:
    def __init__(self, inf):
        n = len(inf); self.n = n
        self.idx = np.zeros((n, 4), dtype=np.int64); self.w = np.zeros((n, 4)); self.d = np.zeros((n, 4, 3)); self.dom = np.zeros(n, dtype=np.int64)
        for i, l in enumerate(inf):
            for j, (b, w, d) in enumerate(l[:4]): self.idx[i, j] = b; self.w[i, j] = w; self.d[i, j] = d
            self.dom[i] = max(l, key=lambda x: x[1])[0]   # Unity: boneIndex0 = o de maior peso

    def pele(self, P, R, S):
        """Vértices no mundo: soma peso · (P[osso] + R[osso] · (S[osso] · d))."""
        dl = self.d * S[self.idx]                                   # (n,4,3)
        g = np.einsum("nkij,nkj->nki", R[self.idx], dl) + P[self.idx]
        return (g * self.w[:, :, None]).sum(axis=1)


class Chao:
    """As superfícies gravadas de um caso (ver LIMITE DO CHÃO no cabeçalho)."""
    def __init__(self, am, lados):
        vistos = set(); L = []
        for hit, p, n in am:
            ch = (hit, round(p[0], 3), round(p[1], 3), round(p[2], 3))
            if ch in vistos: continue
            vistos.add(ch); L.append((hit, p, n))
        self.hit = np.array([a[0] for a in L], dtype=bool); self.p = np.array([a[1] for a in L], dtype=float).reshape(-1, 3); self.nm = np.array([a[2] for a in L], dtype=float).reshape(-1, 3)
        self.nm[~self.hit] = (0, 1, 0)
        from scipy.spatial import cKDTree
        self.arv = cKDTree(self.p[:, [0, 2]]) if len(self.p) else None
        hy = self.p[self.hit, 1] if len(self.p) else np.zeros(0)
        # caso "plano" = todas as amostras bateram, num mesmo nível (3 cm) e de normal para cima; senão há beira/degrau/rampa
        self.plano = len(hy) > 0 and bool(self.hit.all()) and float(hy.max() - hy.min()) < 0.03 and bool((np.abs(self.nm[:, 1]) > 0.98).all())
        self.lp = np.array([l[0] for l in lados]).reshape(-1, 3); self.ln = np.array([l[1] for l in lados]).reshape(-1, 3)

    def y(self, Q):
        """Altura do chão embaixo de cada ponto (nan = sem chão gravado ali)."""
        Q = np.atleast_2d(Q)
        if len(self.p) == 0: return np.full(len(Q), np.nan)
        if self.plano: return np.full(len(Q), float(np.median(self.p[:, 1])))
        k = min(16, len(self.p)); dist, ii = self.arv.query(Q[:, [0, 2]], k=k, distance_upper_bound=RAIO_AM)
        if k == 1: dist = dist[:, None]; ii = ii[:, None]
        fora = ~np.isfinite(dist); ii = np.where(fora, 0, ii)
        dx = Q[:, None, 0] - self.p[ii, 0]; dz = Q[:, None, 2] - self.p[ii, 2]; nm = self.nm[ii]
        ny = np.where(np.abs(nm[:, :, 1]) > 0.2, nm[:, :, 1], 1.0)
        Y = self.p[ii, 1] - (nm[:, :, 0] * dx + nm[:, :, 2] * dz) / ny
        serve = ~fora & self.hit[ii] & (np.abs(nm[:, :, 1]) > 0.5) & (Y <= Q[:, None, 1] + TOL_CIMA)
        dh = np.where(serve, dist, np.inf); i = dh.argmin(axis=1); r = np.arange(len(Q)); g = Y[r, i]; perto = dh[r, i]
        falta = np.where(~fora & ~self.hit[ii], dist, np.inf).min(axis=1)
        g[~np.isfinite(perto) | (falta < perto)] = np.nan
        return g

    def dentro_lado(self, V):
        """Maior profundidade (m) dos vértices atrás de uma face ao lado gravada (disco de RAIO_LADO)."""
        pior = 0.0
        for p, n in zip(self.lp, self.ln):
            r = V - p; d = r @ n; t = r - d[:, None] * n; m = (d < 0) & (d > -0.10) & ((t * t).sum(axis=1) < RAIO_LADO * RAIO_LADO)
            if m.any(): pior = max(pior, float(-d[m].min()))
        return pior


class Caso:
    def __init__(self, nome, dados, malhas, pele):
        self.nome = nome; b0 = dados[0]["ossos"]; nb = max(b0) + 1
        self.P0 = np.zeros((nb, 3)); self.R0 = np.zeros((nb, 3, 3)); self.S = np.ones((nb, 3)); self.nomes = [""] * nb
        for b, o in b0.items(): self.P0[b] = o["p"]; self.R0[b] = qmat(o["q"]); self.S[b] = o["s"]; self.nomes[b] = o["nome"]
        self.difLod = 0.0
        for si, d in dados.items():
            for b, o in d["ossos"].items(): self.difLod = max(self.difLod, float(np.abs(o["p"] - self.P0[b]).max()))
        self.malhas = [malhas[dados[si]["malha"]] for si in sorted(dados)]
        am = []; lados = []
        for si in sorted(dados): am += dados[si]["am"]; lados += dados[si]["lados"]
        self.chao = Chao(am, lados)
        self.cad = [b for b in range(nb) if len(self.nomes[b]) == 6 and self.nomes[b][0] == "c" and self.nomes[b][3] == "_"]
        self.cad.sort(key=lambda b: self.nomes[b])
        self.L = [0.0] + [float(np.linalg.norm(self.P0[self.cad[j]] - self.P0[self.cad[j - 1]])) for j in range(1, len(self.cad))]
        self.P = self.P0.copy(); self.R = self.R0.copy()
        # vértices por osso: da LINHA (1ª malha, como o teste) e de toda a pele do LOD0 (malhas 0 e 1)
        self.vLinha = {b: np.nonzero(self.malhas[0].dom == b)[0] for b in self.cad}
        self.vLaco = {b: np.nonzero(self.malhas[1].dom == b)[0] for b in self.cad}

    def peles(self, quais=(0, 1)): return [self.malhas[i].pele(self.P, self.R, self.S) for i in quais]

    # ------------------------------------------------------------ a medida do teste
    def medir(self, amassar=False):
        V = [m.pele(self.P, self.R, self.S) for m in self.malhas]; G = [self.chao.y(v) for v in V]
        amass = 0.0
        if amassar:   # MODELO "papel mole": vértice que ficaria abaixo do chão encosta nele (ALVO acima) — NÃO é osso, é a malha
            for v, g in zip(V, G):
                m = np.isfinite(g) & (v[:, 1] < g + ALVO)
                if m.any(): amass = max(amass, float((g[m] + ALVO - v[m, 1]).max())); v[m, 1] = g[m] + ALVO
        r = dict(nA=0, ok=0, okP=0, dentro=0, sem=0, piorF=0.0, piorFP=0.0, fol=[], folP=[], amass=amass)
        gB = self.chao.y(self.P[self.cad] + np.array([0, 0.05 - TOL_CIMA, 0]))   # raio do osso: sai 5 cm acima dele
        for j in range(1, len(self.cad)):
            b = self.cad[j]; g = gB[j]
            if not np.isfinite(g) or self.P[b][1] - g > ALCANCE: r["sem"] += 1; continue
            def folga(listas):
                f = np.inf
                for v, gg, ids in listas:
                    if len(ids) == 0: continue
                    h = v[ids, 1] - gg[ids]; h = h[np.isfinite(h)]
                    if len(h): f = min(f, float(h.min()))
                return ALCANCE if not np.isfinite(f) else f
            f = folga([(V[0], G[0], self.vLinha[b])]); fp = folga([(V[0], G[0], self.vLinha[b]), (V[1], G[1], self.vLaco[b])])
            r["nA"] += 1; r["fol"].append(f); r["folP"].append(fp)
            if f < -0.001: r["dentro"] += 1
            elif f <= LIMITE: r["ok"] += 1
            if -0.001 <= fp <= LIMITE: r["okP"] += 1
            r["piorF"] = max(r["piorF"], f); r["piorFP"] = max(r["piorFP"], fp)
        pen = 0.0; penLod = 0.0
        for i, (v, g) in enumerate(zip(V, G)):
            h = g - v[:, 1]; h = h[np.isfinite(h)]; p = float(h.max()) if len(h) and h.max() > 0 else 0.0
            p = max(p, self.chao.dentro_lado(v))
            if i < 2: pen = max(pen, p)
            else: penLod = max(penLod, p)
        r["pen"] = pen; r["penLod"] = penLod
        r["comp"] = max(abs(float(np.linalg.norm(self.P[self.cad[j]] - self.P[self.cad[j - 1]])) - self.L[j]) / self.L[j] for j in range(1, len(self.cad)))
        hh = [self.P[self.cad[j]][1] - gB[j] for j in range(1, len(self.cad)) if np.isfinite(gB[j])]
        r["altOsso"] = max(hh) if hh else 0.0
        return r

    # ------------------------------------------------------------ a corrente
    def montar(self, h, rolo=None):
        """A CADEIA, da raiz para a ponta: cada junta fica a L[j] da anterior (trecho rígido), no rumo horizontal que a física
        deixou, na altura h[j] sobre o chão embaixo DELA (o trecho gira em torno da junta anterior; se o chão embaixo muda de
        nível — degrau, rampa — a junta dobra). Sem chão embaixo: o trecho fica como a física deixou (pendurado). Depois cada
        osso aponta para o seguinte pela menor rotação a partir da pose assentada, mais o giro rolo[j] em volta do trecho."""
        cad = self.cad; n = len(cad); P = self.P; P[:] = self.P0; semchao = [False] * n; rumo = None
        for j in range(1, n):
            a = P[cad[j - 1]]; d0 = self.P0[cad[j]] - self.P0[cad[j - 1]]; L = self.L[j]
            u = np.array([d0[0], 0.0, d0[2]]); nu = np.linalg.norm(u)
            if nu > 0.02 * L: rumo = u / nu
            elif rumo is None: rumo = np.array([1.0, 0, 0])
            p = a + d0 * (L / max(np.linalg.norm(d0), 1e-9)); ok = False
            for it in range(4):
                g = self.chao.y(p[None, :] + np.array([0, 0.05 - TOL_CIMA, 0]))[0]
                if not np.isfinite(g) or p[1] - g > ALCANCE + 0.2: ok = False; break
                dy = min(max(g + h[j] - a[1], -L), L); p = a + rumo * math.sqrt(max(L * L - dy * dy, 0.0)) + np.array([0, dy, 0]); ok = True
            if not ok: p = a + d0 * (L / max(np.linalg.norm(d0), 1e-9)); semchao[j] = True
            P[cad[j]] = p
        for j in range(n):
            b = cad[j]; novo = P[cad[j + 1]] - P[b] if j < n - 1 else P[b] - P[cad[j - 1]]
            velho = self.R0[b][:, 1]   # o eixo do trecho no osso é o +Y dele (analise_pele.py)
            R = de_para(velho, novo) @ self.R0[b]
            if rolo is not None and rolo[j] != 0.0: R = eixo_ang(novo, rolo[j]) @ R
            self.R[b] = R
        return semchao

    def rolo_baixo(self):
        """Por osso: o giro em volta do trecho que deixa a pele rígida DELE (linha + laços) com a menor altura para baixo."""
        cad = self.cad; rolo = [0.0] * len(cad)
        for j in range(0, len(cad)):
            b = cad[j]
            # d do osso dominante: a coluna dele em cada vértice
            D = []
            for m, ids in ((0, self.vLinha[b]), (1, self.vLaco[b])):
                M = self.malhas[m]
                for i in ids:
                    k = int(np.nonzero(M.idx[i] == b)[0][0]); D.append(M.d[i, k] * self.S[b])
            if not D: continue
            D = np.array(D); eixo = self.R[b][:, 1]; melhor = (np.inf, 0.0)
            for g in range(72):
                ang = math.radians(g * 5.0); ang = ang - 2 * math.pi if ang > math.pi else ang
                y = (eixo_ang(eixo, ang) @ self.R[b] @ D.T)[1]; nota = float(-y.min()) + 1e-5 * abs(ang)
                if nota < melhor[0]: melhor = (nota, ang)
            rolo[j] = melhor[1]
        return rolo

    def pousar(self, quem="pele", rolar=False):
        """Resolve as alturas das juntas EM CADEIA até o vértice mais baixo de cada trecho ficar a ALVO do chão.
        quem = "pele" (linha + laços decidem a altura) ou "linha" (só a linha; os laços são ignorados)."""
        n = len(self.cad); h = [0.02] * n; rolo = None; voltas = 0
        self.montar(h)
        if rolar: rolo = self.rolo_baixo(); self.montar(h, rolo)
        for j in range(1, n):   # 1º palpite: a descida da pele rígida DELE abaixo do osso, na rotação que ele tem agora
            b = self.cad[j]; baixo = 0.0
            for m, ids in ((0, self.vLinha[b]),) + (((1, self.vLaco[b]),) if quem == "pele" else ()):
                M = self.malhas[m]
                if len(ids) == 0: continue
                col = (M.idx[ids] == b).argmax(axis=1); D = M.d[ids, col] * self.S[b]; baixo = max(baixo, float(-(self.R[b] @ D.T)[1].min()))
            h[j] = baixo + ALVO
        self.montar(h, rolo)
        for volta in range(VOLTAS):
            voltas = volta + 1; V = self.peles(); G = [self.chao.y(v) for v in V]; maior = 0.0
            for j in range(1, n):
                b = self.cad[j]; f = np.inf; r0 = self.cad[0]
                grupos = ((0, self.vLinha[b]),) + (((1, self.vLaco[b]),) if quem == "pele" else ())
                if j == 1: grupos += ((0, self.vLinha[r0]),) + (((1, self.vLaco[r0]),) if quem == "pele" else ())   # a pele da raiz decide com o 1º osso
                for m, ids in grupos:
                    if len(ids) == 0: continue
                    x = V[m][ids, 1] - G[m][ids]; x = x[np.isfinite(x)]
                    if len(x): f = min(f, float(x.min()))
                if not np.isfinite(f): continue
                d = ALVO - f; h[j] = min(max(h[j] + d * 0.5, -0.05), ALCANCE); maior = max(maior, abs(d))
            self.montar(h, rolo)
            if maior < FIM: break
        return voltas

    def b33(self):
        """RÉPLICA do que o CaudaFisica do b33 faz (copia_b33/CaudaFisica.cs, Trecho33 + Acabar33), sem a conferência por raios:
        1 volta raiz->ponta (segue o anterior, DEITA pela pele rígida do osso, POUSA pela pele misturada na pose DO MOMENTO,
        comprimento no plano) + 1 volta de acerto de até ±50 mm pela normal SEM refazer o comprimento."""
        cad = self.cad; n = len(cad); P = self.P; R = self.R; P[:] = self.P0; R[:] = self.R0; nS = np.array([0.0, 1.0, 0.0]); pous = [False] * n
        def menor(b):
            f = np.inf
            for m, ids in ((0, self.vLinha[b]), (1, self.vLaco[b])):
                if len(ids) == 0: continue
                M = self.malhas[m]; v = ((np.einsum("nkij,nkj->nki", R[M.idx[ids]], M.d[ids] * self.S[M.idx[ids]]) + P[M.idx[ids]]) * M.w[ids][:, :, None]).sum(axis=1)
                g = self.chao.y(v); x = v[:, 1] - g; x = x[np.isfinite(x)]
                if len(x): f = min(f, float(x.min()))
            return f
        for j in range(1, n):
            b = cad[j]; a = P[cad[j - 1]]; L = self.L[j]; dv = P[b] - a; P[b] = a + dv * (L / max(np.linalg.norm(dv), 1e-9))
            g = self.chao.y(P[b][None, :] + np.array([0, 0.05 - TOL_CIMA, 0]))[0]
            if not np.isfinite(g) or P[b][1] - g > ALCANCE: continue
            dire = P[cad[j + 1]] - P[b] if j < n - 1 else P[b] - a; dP = dire.copy(); dP[1] = 0
            if dP @ dP <= 0.03 * (dire @ dire): dP = P[b] - a; dP[1] = 0
            R[b] = de_para(self.R0[b][:, 1], dP) @ self.R0[b]
            D = []
            for m, ids in ((0, self.vLinha[b]), (1, self.vLaco[b])):
                M = self.malhas[m]
                for i in ids: D.append(M.d[i, int(np.nonzero(M.idx[i] == b)[0][0])] * self.S[b])
            D = np.array(D); melhor = (np.inf, R[b])
            for gi in range(36):
                Rg = eixo_ang(dP, math.radians(gi * 10.0)) @ R[b]; y = (Rg @ D.T)[1]; nota = float(y.max() - y.min()) + 1e-7 * gi
                if nota < melhor[0]: melhor = (nota, Rg)
            R[b] = melhor[1]
            s = menor(b)
            if np.isfinite(s): P[b] = P[b] + nS * max(ALVO - s, -(ALCANCE + 0.05))
            dv = P[b] - a; hn = dv[1]; dp = np.array([dv[0], 0, dv[2]]); tem = np.linalg.norm(dp); quer = math.sqrt(max(L * L - hn * hn, 0.0))
            if tem > 1e-5 and quer > 1e-4: P[b] = a + nS * hn + dp * (quer / tem)
            pous[j] = True
        for j in range(1, n):
            if not pous[j]: continue
            b = cad[j]; s = menor(b)
            if np.isfinite(s) and abs(ALVO - s) > 0.0003: P[b] = P[b] + nS * min(max(ALVO - s, -0.05), 0.05)
        return 2

    def teto(self):
        """Limite GEOMÉTRICO de qualquer regra que só mexe em ossos: por osso, a menor descida possível dos laços rígidos dele
        abaixo do eixo (melhor giro) e a da linha. A linha só chega a <= 8 mm se (descida do laço − descida da linha) <= 8 − 3."""
        r = []
        for j in range(1, len(self.cad)):
            b = self.cad[j]; M = self.malhas[1]; ids = self.vLaco[b]; ML = self.malhas[0]; il = self.vLinha[b]
            if len(ids) == 0: r.append((self.nomes[b], 0.0, 0.0, 0)); continue
            D = np.array([M.d[i, int(np.nonzero(M.idx[i] == b)[0][0])] * self.S[b] for i in ids])
            DL = np.array([ML.d[i, int(np.nonzero(ML.idx[i] == b)[0][0])] * self.S[b] for i in il]) if len(il) else np.zeros((1, 3))
            melhor = np.inf; lin = 0.0
            for g in range(72):
                t = math.radians(g * 5.0); c = math.cos(t); s = math.sin(t)
                baixo = float(-(D[:, 0] * c + D[:, 2] * s).min()); bl = float(-(DL[:, 0] * c + DL[:, 2] * s).min())
                if baixo < melhor: melhor = baixo; lin = bl
            r.append((self.nomes[b], melhor, lin, len(ids)))
        return r


REGRAS = [
    ("R0", "pose gravada (jogo original, resolvedor de esferas)", lambda c: 0, False),
    ("B33", "réplica do b33: 1 volta + acerto ±50 mm, pele rígida/misturada do momento", lambda c: c.b33(), False),
    ("R1", "CADEIA, altura pela pele toda (linha+laços), sem giro", lambda c: c.pousar("pele", False), False),
    ("R2", "CADEIA, altura pela pele toda, com giro por osso (laço deitado)", lambda c: c.pousar("pele", True), False),
    ("R3", "CADEIA, altura só pela LINHA (laços ignorados)", lambda c: c.pousar("linha", False), False),
    ("R4", "R3 + MODELO papel mole: vértice do laço abaixo do chão encosta nele (mexe na malha, não é osso)", lambda c: c.pousar("linha", False), True),
]


def main():
    a = sys.argv[1:]; arq = COLETA; so = None
    if "--coleta" in a: arq = a[a.index("--coleta") + 1]
    if "--regra" in a: so = a[a.index("--regra") + 1]
    nomes, pele, casos = ler(arq); malhas = {n: Malha(pele[n]) for n in nomes}
    out = []
    def P(s=""): print(s); out.append(s)
    P("T26 b34 sim2 — coleta %s: %d malhas, %d vértices, %d casos" % (os.path.basename(arq), len(nomes), sum(m.n for m in malhas.values()), len(casos)))
    cs = [Caso(n, casos[n], malhas, pele) for n in sorted(casos)]
    P("pose dos ossos igual nos 6 LODs de cada caso: maior diferença %.4f m; trecho de repouso %.1f mm; amostras de chão por caso: %d..%d" % (max(c.difLod for c in cs), cs[0].L[5] * 1000, min(len(c.chao.p) for c in cs), max(len(c.chao.p) for c in cs)))
    # teto geométrico
    t = cs[0].teto(); pode = sum(1 for nm, bx, ln, nv in t if bx - ln <= (LIMITE - ALVO) + 1e-9)
    P("\nTETO GEOMÉTRICO de qualquer regra que só mexe em OSSOS (laço rígido no osso; melhor giro em volta do trecho), por osso:")
    P("  osso: descida mínima do laço abaixo do eixo (mm) / da linha (mm) -> folga mínima da LINHA com o laço a 3 mm do chão")
    P("  " + "  ".join("%s:%.0f/%.0f->%.0f" % (nm[4:], bx * 1000, ln * 1000, max(bx - ln, 0) * 1000 + 3) for nm, bx, ln, nv in t))
    P("  ossos em que a linha PODE chegar a <= 8 mm sem o laço entrar no chão: %d de %d = %.1f%%  (critério pede 95%%)" % (pode, len(t), 100.0 * pode / len(t)))
    real = {}
    try:
        for l in io.open(os.path.join(os.path.dirname(arq), "b33c_casos.csv"), encoding="utf-8", errors="replace"):
            c = l.split(";")
            if len(c) > 12 and c[0] != "id": real[c[0]] = float(c[12])
    except IOError: pass
    planos = [c.nome for c in cs if c.chao.plano]
    P("\nCASOS PLANOS (todas as amostras num nível só, sem amostra vazia): %d — %s" % (len(planos), " ".join(planos)))
    P("CASOS COM BEIRA/DEGRAU/RAMPA ou sem amostras: %s  (aqui o chão gravado tem resolução de 9 cm: 'dentro' perto da beira NÃO é confiável)" % " ".join(c.nome for c in cs if not c.chao.plano))
    resumo = []
    for sig, desc, fn, amassar in REGRAS:
        if so and sig != so: continue
        P("\n=== %s — %s" % (sig, desc))
        P("caso      chão  linha<=8  pele<=8  DENTRO  semchão | pior folga linha/pele mm | dentro LOD0 mm  LOD1-2 mm | trecho %  | osso máx mm | voltas" + (" | amassou até mm" if amassar else ""))
        TP = dict(nA=0, ok=0, okP=0, dentro=0, pen=0.0); T = dict(nA=0, ok=0, okP=0, dentro=0, sem=0, pen=0.0, penLod=0.0, comp=0.0, piorF=0.0, piorFP=0.0, alt=0.0, amass=0.0); linhas = []
        for c in cs:
            c.P[:] = c.P0; c.R[:] = c.R0; v = fn(c); r = c.medir(amassar)
            P("%-9s %4d %8d %8d %7d %8d | %10.0f / %-8.0f | %12.1f %10.1f | %8.2f | %10.0f | %4d" % (c.nome, r["nA"], r["ok"], r["okP"], r["dentro"], r["sem"], r["piorF"] * 1000, r["piorFP"] * 1000, r["pen"] * 1000, r["penLod"] * 1000, r["comp"] * 100, r["altOsso"] * 1000, v) + (" | %8.0f" % (r["amass"] * 1000) if amassar else ""))
            if sig == "R0" and c.nome in real: P("          ^ calibração: o teste de verdade mediu neste caso (jogo original, mesma rodada da coleta) cauda dentro %.0f mm" % real[c.nome])
            if c.chao.plano:
                for k in ("nA", "ok", "okP", "dentro"): TP[k] += r[k]
                TP["pen"] = max(TP["pen"], r["pen"], r["penLod"])
            for k in ("nA", "ok", "okP", "dentro", "sem"): T[k] += r[k]
            T["pen"] = max(T["pen"], r["pen"]); T["penLod"] = max(T["penLod"], r["penLod"]); T["comp"] = max(T["comp"], r["comp"]); T["piorF"] = max(T["piorF"], r["piorF"]); T["piorFP"] = max(T["piorFP"], r["piorFP"]); T["alt"] = max(T["alt"], r["altOsso"]); T["amass"] = max(T["amass"], r["amass"])
            for j, b in enumerate(c.cad): linhas.append("%s;%s;%.6f;%.6f;%.6f" % (c.nome, c.nomes[b], c.P[b][0], c.P[b][1], c.P[b][2]))
        pa = 100.0 * T["ok"] / max(1, T["nA"]); pp = 100.0 * T["okP"] / max(1, T["nA"]); pen = max(T["pen"], T["penLod"])
        passaA = pa >= 95.0 and pen <= 0.0005 and T["dentro"] == 0 and T["comp"] <= 0.05
        passaP = pp >= 95.0 and pen <= 0.0005 and T["comp"] <= 0.05
        P("TOTAL %s: ossos com chão %d; conta A (LINHA, a do teste) %d = %.1f%%; conta A-pele (linha+laços) %d = %.1f%%; DENTRO %d; dentro máx LOD0 %.1f mm, LOD1-2 %.1f mm; trecho %.2f%%; pior folga da linha %.0f mm; osso mais alto %.0f mm%s" % (sig, T["nA"], T["ok"], pa, T["okP"], pp, T["dentro"], T["pen"] * 1000, T["penLod"] * 1000, T["comp"] * 100, T["piorF"] * 1000, T["alt"] * 1000, ("; malha amassada até %.0f mm" % (T["amass"] * 1000)) if amassar else ""))
        P("  só os CASOS PLANOS: ossos com chão %d; conta A (linha) %.1f%%; conta A-pele %.1f%%; DENTRO %d; dentro máx %.1f mm" % (TP["nA"], 100.0 * TP["ok"] / max(1, TP["nA"]), 100.0 * TP["okP"] / max(1, TP["nA"]), TP["dentro"], TP["pen"] * 1000))
        P("VEREDITO %s: pelo teste como está (conta A = linha): %s | pela pele toda (conta A-pele): %s" % (sig, "PASSA" if passaA else "NÃO PASSA", "PASSA" if passaP else "NÃO PASSA"))
        resumo.append((sig, desc, T["nA"], pa, pp, pen * 1000, T["comp"] * 100, T["piorF"] * 1000, T["alt"] * 1000, passaA, passaP, T["amass"] * 1000 if amassar else None, TP["nA"], 100.0 * TP["ok"] / max(1, TP["nA"]), 100.0 * TP["okP"] / max(1, TP["nA"]), TP["pen"] * 1000))
        io.open(os.path.join(AQUI, "sim2_ossos_%s.csv" % sig), "w", encoding="utf-8", newline="\n").write("caso;osso;x;y;z\n" + "\n".join(linhas) + "\n")
    P("\nTABELA DAS REGRAS (16 casos)")
    P("regra | ossos c/ chão | conta A linha % | conta A-pele % | dentro mm | trecho % | pior folga linha mm | osso mais alto mm | teste como está | pela pele toda | malha amassada mm")
    for r in resumo:
        P("%-5s | %4d | %6.1f | %6.1f | %6.1f | %6.2f | %5.0f | %5.0f | %-9s | %-9s | %s | planos: %d ossos, A %.1f%%, A-pele %.1f%%, dentro %.1f mm |  %s" % (r[0], r[2], r[3], r[4], r[5], r[6], r[7], r[8], "PASSA" if r[9] else "NÃO PASSA", "PASSA" if r[10] else "NÃO PASSA", "-" if r[11] is None else "%.0f" % r[11], r[12], r[13], r[14], r[15], r[1]))
    if not so: io.open(os.path.join(AQUI, "sim2_saida.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
