# -*- coding: utf-8 -*-
# T26 b18 rev5 (24/11/2026): rev4 (todos os vértices: bola livre / cápsula livre / raio por vértice) mais:
#  A. CERTIFICADO COM FOLGA: o osso cujos grupos passam com CL de folga (bola: |m-osso|+raio+CL <= R; cápsula de raio+CL livre) fica
#     certificado. Enquanto nenhum osso que puxa os vértices dele (nem a pipa) andou mais que a folga desde então, ele NÃO é
#     conferido de novo (0 consultas). Prova: pos_v = soma w_j T_j(v) => |delta pos_v| <= max_j (|delta p_j| + 2 sen(ang_j/2) * braço),
#     braço = maior distância de um vértice do osso a um osso que o puxa; o raio osso->vértice anda no máximo isso; folga > isso => livre.
#     O certificado vence em 0,5 s (cenário que se mexe).
#  B. TETO de consultas por cadeia por quadro (TETO): se a conferência não cabe, a cadeia VOLTA para a última pose conferida limpa
#     (limpoP/limpoR, se a raiz está no mesmo lugar) e tenta de novo no quadro seguinte, partindo parada (passo menor, certificados valem).
#     Sem pose limpa para a mesma raiz (pipa andando): continua no quadro seguinte de onde parou.
#     Para a fita não ficar parada para sempre, o quadro seguinte a um que bateu no teto tem o dobro do teto (até 8x); fechou, volta a 1x.
#     O teto vale sempre, também no quadro do teleporte: fita que NASCE atravessada (sem pose limpa) sai em alguns quadros.
#  C. VÃO MAIS ESTREITO QUE A FITA: se os vértices de um osso batem em normais opostas, ou sair por um lado não resolve, o osso fica
#     "apertado": passa a colidir (Solida) com raio = meia-largura + 2 cm, logo não entra mais em vão em que a fita não cabe; a cadeia
#     volta para a pose limpa; sem pose limpa (teleporte dentro do vão), a ponta da fita a partir dele dobra em zigue-zague sobre os dois
#     ossos anteriores (que estão fora do vão) e é conferida ali. A marca vale enquanto a raiz não andar 1 m.
import sys, os, numpy as np
sys.dont_write_bytecode = True
import sim_fita3 as T
S = T.S
from geo import *
NB = S.NB; RAIZ = S.RAIZ
CL = float(os.environ.get("CL", "0.01")); TETO = int(os.environ.get("TETO", "220")); VENCE = 0.5


def preparar(G):
    for k in range(1, NB):
        g = G[k]
        if g is None: continue
        ks = g["K"][g["W"] > 0]; cad = ks[ks != RAIZ]
        g["jmin"] = int(cad.min()); g["jmax"] = int(cad.max()); g["fora"] = bool((ks == RAIZ).any())
        g["braco"] = float(np.linalg.norm(g["L"], axis=2)[g["W"] > 0].max())
    return G


class Fita5(T.Fita3):
    def __init__(self, cena, G, teto=TETO):
        T.Fita3.__init__(self, cena, G, False)
        self.cert = np.full(NB, -1.0); self.certT = np.zeros(NB); self.rP = [None] * NB; self.rR = [None] * NB
        self.apertado = np.zeros(NB, bool); self.rc = S.RCK.copy(); self.teto = teto; self.sem_teto = False; self.gasto = 0; self.total = 0
        self.limpo = False; self.nvolta = 0; self.nfold = 0; self.nteto = 0; self.npreso = 0; self.pulados = 0; self.vistos = 0
        self.retomar = 1; self.pq = 0; self.tq = 0; self.mul = 1; self.hist = {1: 0, 2: 0, 4: 0, 8: 0}; self.dorme = -1.0; self.ndorme = 0

    # ------------------------------------------------------------------ A. certificado
    def andou(self, k):
        g = self.G[k]; a, b = g["jmin"], g["jmax"] + 1
        dp = np.linalg.norm(self.p[a:b] - self.rP[k][a:b], axis=1)
        tr = np.clip((np.einsum("kab,kab->k", self.R[a:b], self.rR[k][a:b]) - 1) / 2, -1, 1); ang = np.arccos(tr)
        return float((dp + 2 * np.sin(ang / 2) * g["braco"]).max())            # a raiz (pipa) está parada na simulação

    def certificar(self, k, folga):
        self.cert[k] = folga; self.certT[k] = self.t
        if folga > 0: self.rP[k] = self.p.copy(); self.rR[k] = self.R.copy()

    def q(self, n):
        self.gasto += n; self.tq += n; self.total += n

    def estouro(self): return (not self.sem_teto) and self.gasto > self.teto * self.mul

    # ------------------------------------------------------------------ conferência de um osso
    def pior5(self, k):
        """devolve (pior, normal, peso do dono, certificável, incompleto, normais opostas)"""
        g = self.G[k]; m, r = self.grupos(k); c = self.p[k]
        hi = g["alc"] + 0.03; lo = 0.0
        for i in range(4):
            md = (lo + hi) / 2; self.q(1)
            if self.cena.checksphere(c, md): hi = md
            else: lo = md
        dm = np.linalg.norm(m - c, axis=1)
        W = S.pele(self.p, self.R, g["K"], g["W"], g["L"])
        self.folga_lim = min(self.folga_lim, float((r[g["grupo"]] - np.linalg.norm(W - m[g["grupo"]], axis=1)).min()))
        bolaC = dm + r + CL <= lo; bola0 = (dm + r <= lo) & ~bolaC
        resto = np.where(~(bolaC | bola0))[0]; toca = np.zeros(len(m), bool); cert = not bola0.any()
        if len(resto):
            tc = T.checkcapsule(self.cena, c, m[resto], r[resto] + CL); self.q(len(resto)); self.caps += len(resto)
            ix2 = resto[tc]
            if len(ix2):
                cert = False
                t0 = T.checkcapsule(self.cena, c, m[ix2], r[ix2]); self.q(len(ix2)); self.caps += len(ix2); toca[ix2] = t0
        sel = toca[g["grupo"]]
        if (~sel).any(): self.livres_dentro = max(self.livres_dentro, float(penetracao(self.cena, np.repeat(c[None], (~sel).sum(), 0), W[~sel]).max()))
        if not sel.any(): return 0.0, None, 1.0, cert, self.estouro(), False
        Ws = W[sel]; self.q(len(Ws)); self.raios += len(Ws)
        hit, pt, n, t = self.cena.linecast(c, Ws); prof = np.where(hit, np.einsum("ij,ij->i", pt - Ws, n), 0)
        i = prof.argmax()
        if prof[i] <= 0: return 0.0, None, 1.0, False, self.estouro(), False
        nd = n[prof > 0]; oposta = bool((nd @ n[i] < -0.7).any())
        return prof[i], n[i], g["wd"][sel][i], False, self.estouro(), oposta

    def amostras_cadeia(self):
        c = self.cena; mexeu = False; self.sobra = 0.0; self.estourou = False; self.preso = -1
        for passo in range(NB - 1):
            k = 1 + (self.retomar - 1 + passo) % (NB - 1)
            if self.G[k] is None: continue
            if self.estouro(): self.retomar = k; self.estourou = True; break
            self.vistos += 1
            if self.cert[k] > 0 and self.t - self.certT[k] < VENCE + 0.02 * k and self.andou(k) < self.cert[k]: self.pulados += 1; continue
            self.q(1); self.cx += 1
            if not c.checksphere(self.p[k], self.G[k]["alc"] + 0.03 + CL): self.certificar(k, CL); continue
            c0 = self.p[k].copy(); pior, nP, wP, cert, inc, op = self.pior5(k); n0 = None
            if inc: self.retomar = k; self.estourou = True; self.cert[k] = -1; break
            for it in range(10):
                if pior <= 0 or op: break
                if n0 is not None and nP @ n0 < -0.5: op = True; break
                q = self.p[k] + nP * ((pior + S.FOLGA) / max(wP, 0.5))
                if c.linecast1(self.p[k - 1], q) is not None or c.checksphere(q, 0.003): break
                n0 = nP; self.p[k] = q; pior, nP, wP, cert, inc, op = self.pior5(k)
                if inc: break
            if not np.array_equal(self.p[k], c0):
                self.prev[k] = (self.prev[k] + (self.p[k] - c0)) * 0.2 + self.p[k] * 0.8; self.ok[k] = self.p[k].copy(); mexeu = True
            if inc: self.retomar = k; self.estourou = True; self.cert[k] = -1; break
            if pior > 0 or op:
                self.sobra = max(self.sobra, pior, 1e-9); self.cert[k] = -1
                if self.preso < 0 or k < self.preso: self.preso = k
                continue
            self.certificar(k, CL if cert else -1.0)
        return mexeu

    # ------------------------------------------------------------------ C. vão estreito
    def apertar(self, k):
        for j in (k - 1, k, k + 1):
            if 1 <= j < NB: self.apertado[j] = True; self.rc[j] = max(S.RCK[j], S.MEIA + 0.02)

    def dobrar(self, k):
        """sem pose limpa: do osso k até a ponta, zigue-zague sobre os dois ossos anteriores (fora do vão), afastado da superfície."""
        A = self.p[k - 1].copy(); B = self.p[k - 2].copy() if k >= 2 else A + np.array([0, S.COMP[k], 0])
        n = self.cn[k - 1] if self.cn[k - 1].any() else np.array([0, 1., 0])
        sobe = max(0.0, S.MEIA + 0.02 - min(S.RCK[k - 1], S.RCK[max(k - 2, 1)]))
        for j in range(k, NB):
            self.p[j] = (B if (j - k) % 2 == 0 else A) + n * sobe; self.prev[j] = self.p[j].copy(); self.ok[j] = self.p[j].copy()
            self.apertado[j] = True; self.rc[j] = max(S.RCK[j], S.MEIA + 0.02); self.cert[j] = -1
        self.nfold += 1

    def voltar(self):
        self.p = self.limpoP.copy(); self.R = self.limpoR.copy(); self.prev = self.p.copy(); self.ok = self.p.copy(); self.nvolta += 1

    def aplicar(self):
        self.voltas = 0; self.gasto = 0; self.tq = 0; self.quadros += 1; dobrou = False; self.estourou = False
        # descanso: bateu no teto de 8x e ainda não fechou => fica 0,5 s na pose limpa sem consultar nada, depois tenta de novo em 1x
        if self.t < self.dorme and self.limpo and np.linalg.norm(self.p[0] - self.limpoP[0]) < 0.0005:
            self.p = self.limpoP.copy(); self.R = self.limpoR.copy(); self.prev = self.p.copy(); self.ok = self.p.copy(); self.ndorme += 1; return
        while True:
            self.rotacoes()
            if self.voltas >= 6: break
            mex = self.amostras_cadeia()
            pode_voltar = self.limpo and np.linalg.norm(self.p[0] - self.limpoP[0]) < 0.0005
            if self.preso >= 0:
                self.npreso += 1; self.apertar(self.preso)
                if pode_voltar: self.voltar(); break
                if not dobrou: self.dobrar(self.preso); dobrou = True; self.voltas += 1; continue
            if self.estourou:
                self.nteto += 1
                if pode_voltar: self.voltar()
                elif mex: self.rotacoes()
                break
            if not mex:
                if self.sobra <= 0: self.limpoP = self.p.copy(); self.limpoR = self.R.copy(); self.limpo = True
                break
            self.voltas += 1
        self.sem_teto = False
        self.hist[self.mul] += 1
        # sem travar: quadro que bateu no teto dobra o teto do quadro seguinte (até 8x); quadro que fechou volta ao teto normal
        if self.estourou and self.mul >= 8: self.dorme = self.t + 0.5; self.mul = 1
        else: self.mul = min(8, self.mul * 2) if self.estourou else 1
        self.pq = max(self.pq, self.tq)

    def quadro(self, dt):
        S.RCK = self.rc; self.t += dt
        try: S.Fita.quadro(self, dt)
        finally: S.RCK = RCK0


RCK0 = S.RCK
