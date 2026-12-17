# -*- coding: utf-8 -*-
# T26 b18 rev4 (23/11/2026): a fita conferida em TODOS os vértices (os 3 LODs), sem vão entre amostras.
#   Os vértices de cada osso dono (sem repetir) são agrupados em células de CEL m no espaço do osso. Cada grupo tem um centro c (com
#   os pesos médios do grupo) e um raio que LIMITA, na pose atual, a distância de qualquer vértice do grupo ao centro m:
#       pos_v - m = soma_j w_vj (T_j(v) - T_j(c)) + soma_j (w_vj - wm_j)(T_j(c) - T_dono(c))      (soma_j (w_vj - wm_j) = 0)
#       |pos_v - m| <= f*rho + soma_{j != dono} Dmax_j * |T_j(c) - T_dono(c)|                      (T_j rígidas: |T_j(v)-T_j(c)| = f|v-c|)
#   Cada grupo cai em UM de 3 casos, e nos 3 os vértices dele ficam conferidos:
#     1. BOLA LIVRE: |m - osso| + raio <= R, com CheckSphere(osso, R) falso (R achado por 4 bisseções): o grupo está dentro de uma
#        bola sem cenário, e o raio osso->vértice também => conta da prova = 0. Nenhuma consulta por grupo.
#     2. CÁPSULA LIVRE: CheckCapsule(osso, m, raio) falso: a cápsula é convexa e contém o osso e a bola dos vértices => todos os
#        raios osso->vértice do grupo estão livres => conta da prova = 0.
#     3. senão: Linecast osso->vértice em CADA vértice do grupo (a própria conta da prova).
#   Nenhum vértice fica sem conferir: o maior vão possível entre vértices conferidos é 0.
#   Parado: a pose conferida limpa é mantida (ossos a < 0,5 mm e 0,3 graus dela, por até 0,5 s) sem conferir de novo.
# A simulação confere os limites a cada chamada (folga_bola, folga_lim >= 0) e que nenhum grupo dado por livre tem vértice dentro.
import sys, os, numpy as np
sys.dont_write_bytecode = True
ARGS = sys.argv[1:]; sys.argv = sys.argv[:1] + (["x", os.environ["ALT"]] if os.environ.get("ALT") else [])
import sim_fita as S
from geo import *

CEL = float(os.environ.get("CEL", "0.04")); EPS_R = 0.0005; BISSECOES = int(os.environ.get("BIS", "4"))
# teto de consultas (cápsulas + raios) por cadeia por quadro: passou, para e continua no quadro seguinte a partir do osso em que parou
ORC = int(os.environ.get("ORC", "1000"))
NB = S.NB; RAIZ = S.RAIZ
Vt = np.concatenate([m["w"] for m in S.malhas]); Kt, Wt, Lt = S.Kt, S.Wt, S.Lt
amE, DONO = S.medir_amostras(200)


def seg_caixa_dist(A, B, mn, mx):
    """distância de cada segmento A[i]->B[i] à caixa (0 = toca/dentro). Função convexa de t: seção áurea."""
    def f(t):
        P = A + (B - A) * t[:, None]; q = np.maximum(np.maximum(mn - P, P - mx), 0); return np.linalg.norm(q, axis=1)
    lo = np.zeros(len(A)); hi = np.ones(len(A)); g = (5 ** .5 - 1) / 2
    x1 = hi - g * (hi - lo); x2 = lo + g * (hi - lo); f1 = f(x1); f2 = f(x2)
    for _ in range(34):
        m = f1 < f2
        hi = np.where(m, x2, hi); lo = np.where(m, lo, x1)
        x1 = hi - g * (hi - lo); x2 = lo + g * (hi - lo); f1 = f(x1); f2 = f(x2)
    return np.minimum(np.minimum(f1, f2), np.minimum(f(np.zeros(len(A))), f(np.ones(len(A)))))


def checkcapsule(cena, a, M, r):
    """Physics.CheckCapsule(a, M[i], r[i]) contra as caixas (sólidas: mais exigente que a malha de triângulos do Unity)."""
    A = np.repeat(a[None], len(M), 0); toca = np.zeros(len(M), bool)
    for mn, mx in zip(cena.mn, cena.mx): toca |= seg_caixa_dist(A, M, mn, mx) < r
    return toca


def montar(cel=CEL):
    """MedirAmostras novo: por osso dono, todos os vértices sem repetir, agrupados por célula no espaço do osso."""
    G = [None] * NB; tot = 0; ncl = 0
    Pall = np.r_[S.P0, [np.zeros(3)]]; Rall = np.r_[S.R0, [np.eye(3)]]
    for k in range(1, NB):
        idx = np.where(DONO == k)[0]
        if not len(idx): continue
        q = (Kt[idx] == k).argmax(1); lv = Lt[idx, q]
        _, un = np.unique(np.round(lv * 1e4).astype(np.int64), axis=0, return_index=True); idx = idx[np.sort(un)]
        q = (Kt[idx] == k).argmax(1); lv = Lt[idx, q]
        cel_i = np.floor(lv / cel).astype(np.int64); _, inv = np.unique(cel_i, axis=0, return_inverse=True); inv = inv.ravel()
        ordem = np.argsort(inv, kind="stable"); idx = idx[ordem]; inv = inv[ordem]
        ini = np.r_[np.searchsorted(inv, np.arange(inv.max() + 1)), len(idx)]
        wf = np.zeros((len(idx), NB + 1)); np.add.at(wf, (np.arange(len(idx))[:, None], Kt[idx]), Wt[idx])
        cl = []
        for i in range(len(ini) - 1):
            a, b = ini[i], ini[i + 1]; P = Vt[idx[a:b]]; c = (P.min(0) + P.max(0)) / 2; rho = np.linalg.norm(P - c, axis=1).max()
            wm = wf[a:b].mean(0); dmx = np.abs(wf[a:b] - wm).max(0); js = np.where(wm > 0)[0]
            cl.append(dict(js=js, wm=wm[js], dmx=dmx[js], lc=np.einsum("jba,jb->ja", Rall[js], c - Pall[js]), rho=rho))
        nj = max(len(c["js"]) for c in cl); n = len(cl)
        J = np.full((n, nj), RAIZ); WM = np.zeros((n, nj)); DM = np.zeros((n, nj)); LC = np.zeros((n, nj, 3)); RHO = np.array([c["rho"] for c in cl])
        for i, c in enumerate(cl):
            m = len(c["js"]); J[i, :m] = c["js"]; WM[i, :m] = c["wm"]; DM[i, :m] = c["dmx"]; LC[i, :m] = c["lc"]
        G[k] = dict(K=Kt[idx], W=Wt[idx], L=Lt[idx], wd=(Wt[idx] * (Kt[idx] == k)).sum(1), ini=ini, J=J, WM=WM, DM=DM, LC=LC, RHO=RHO,
                    grupo=np.repeat(np.arange(n), np.diff(ini)), alc=np.linalg.norm(lv, axis=1).max())
        tot += len(idx); ncl += n
    return G, tot, ncl


class Fita3(S.Fita):
    """patch rev4: todos os vértices (bola livre / cápsula livre / raio por vértice) e a pose parada guardada."""
    def __init__(self, cena, G, cache=True):
        S.Fita.__init__(self, cena, True, None); self.G = G; self.am = G; self.cache = cache
        self.cx = 0; self.caps = 0; self.raios = 0; self.quadros = 0; self.pulos = 0; self.limpoT = -1.0; self.t = 0.0
        self.pcx = 0; self.pc = 0; self.pr = 0; self.cxq = 0; self.cq = 0; self.rq = 0
        self.folga_lim = np.inf; self.folga_cx = np.inf; self.livres_dentro = 0.0; self.sobra = 0.0; self.nbola = 0; self.ngr = 0

    def grupos(self, k):
        g = self.G[k]; Pall = np.r_[self.p, [np.zeros(3)]]; Rall = np.r_[self.R, [np.eye(3)]]
        T = Pall[g["J"]] + np.einsum("njab,njb->nja", Rall[g["J"]], g["LC"])              # T_j(c)
        m = np.einsum("nj,nja->na", g["WM"], T)
        Tk = T[np.arange(len(T)), (g["J"] == k).argmax(1)]
        r = g["RHO"] + (g["DM"] * np.linalg.norm(T - Tk[:, None, :], axis=2)).sum(1) + EPS_R
        return m, r

    def bola_livre(self, k):
        """maior R (em 4 bisseções de 0 até o alcance do osso + 3 cm) com CheckSphere(osso, R) falso."""
        lo = 0.0; hi = self.G[k]["alc"] + 0.03
        for i in range(BISSECOES):
            md = (lo + hi) / 2; self.cx += 1; self.cxq += 1
            if self.cena.checksphere(self.p[k], md): hi = md
            else: lo = md
        return lo

    def pior_pele(self, k):
        g = self.G[k]; m, r = self.grupos(k); Rl = self.bola_livre(k)
        W = S.pele(self.p, self.R, g["K"], g["W"], g["L"]); dv = np.linalg.norm(W - m[g["grupo"]], axis=1)
        self.folga_lim = min(self.folga_lim, float((r[g["grupo"]] - dv).min()))            # o limite do raio vale?
        nabola = np.linalg.norm(m - self.p[k], axis=1) + r <= Rl; self.nbola += int(nabola.sum()); self.ngr += len(m)
        if nabola.any(): self.folga_cx = min(self.folga_cx, float((Rl - np.linalg.norm(W - self.p[k], axis=1))[nabola[g["grupo"]]].min()))
        toca = np.zeros(len(m), bool); ix = np.where(~nabola)[0]
        if len(ix): toca[ix] = checkcapsule(self.cena, self.p[k], m[ix], r[ix]); self.caps += len(ix); self.cq += len(ix)
        sel = toca[g["grupo"]]
        if (~sel).any(): self.livres_dentro = max(self.livres_dentro, float(penetracao(self.cena, np.repeat(self.p[k][None], (~sel).sum(), 0), W[~sel]).max()))
        if not sel.any(): return 0.0, None, 1.0
        Ws = W[sel]; self.raios += len(Ws); self.rq += len(Ws)
        hit, pt, n, t = self.cena.linecast(self.p[k], Ws); prof = np.where(hit, np.einsum("ij,ij->i", pt - Ws, n), 0)
        i = prof.argmax(); return (prof[i], n[i], g["wd"][sel][i]) if prof[i] > 0 else (0.0, None, 1.0)

    def amostras_cadeia(self):
        c = self.cena; mexeu = False; self.sobra = 0.0; self.estourou = False; ini = getattr(self, "retomar", 1)
        for passo in range(NB - 1):
            k = 1 + (ini - 1 + passo) % (NB - 1)
            if self.cq + self.rq > ORC: self.retomar = k; self.estourou = True; self.sobra = max(self.sobra, 1e-9); self.nest = getattr(self, "nest", 0) + 1; break
            if self.G[k] is None: continue
            self.cx += 1; self.cxq += 1
            if not c.checksphere(self.p[k], self.G[k]["alc"] + 0.03): continue
            c0 = self.p[k].copy(); pior, nP, wP = self.pior_pele(k)
            for it in range(10):
                if pior <= 0: break
                q = self.p[k] + nP * ((pior + S.FOLGA) / max(wP, 0.5))
                if c.linecast1(self.p[k - 1], q) is not None or c.checksphere(q, 0.003): break
                self.p[k] = q
                if self.cq + self.rq > ORC: pior = max(pior, 1e-9); break                 # sem conferir de novo: fica para o quadro seguinte
                pior, nP, wP = self.pior_pele(k)
            self.sobra = max(self.sobra, pior)
            if not np.array_equal(self.p[k], c0):
                self.prev[k] = (self.prev[k] + (self.p[k] - c0)) * 0.2 + self.p[k] * 0.8; self.ok[k] = self.p[k].copy(); mexeu = True
        return mexeu

    def aplicar(self):
        self.voltas = 0; self.cxq = 0; self.cq = 0; self.rq = 0; self.quadros += 1
        while True:
            self.rotacoes()
            if self.voltas == 0 and self.cache and self.limpoT >= 0 and self.t - self.limpoT < 0.5:
                dp = np.linalg.norm(self.p - self.limpoP, axis=1).max()
                tr = np.clip((np.einsum("kab,kab->k", self.R, self.limpoR) - 1) / 2, -1, 1); ang = np.degrees(np.arccos(tr)).max()
                if dp < 0.0005 and ang < 0.3:
                    self.p = self.limpoP.copy(); self.R = self.limpoR.copy(); self.pulos += 1; break
            if self.voltas >= 6: self.limpoT = -1.0; break
            mex = self.amostras_cadeia()
            if self.estourou:
                self.limpoT = -1.0
                if mex: self.rotacoes()
                break
            if not mex:
                if self.sobra <= 0: self.limpoP = self.p.copy(); self.limpoR = self.R.copy(); self.limpoT = self.t
                else: self.limpoT = -1.0
                break
            self.voltas += 1
        self.pcx = max(self.pcx, self.cxq); self.pc = max(self.pc, self.cq); self.pr = max(self.pr, self.rq)

    def quadro(self, dt):
        self.t += dt; S.Fita.quadro(self, dt)


def resumo():
    G, tot, ncl = montar()
    rhos = np.concatenate([g["RHO"] for g in G if g])
    print("rev4: %d vértices sem repetir de %d (os 3 LODs), em %d grupos de %.0f cm (raio em repouso: média %.1f mm, máx %.1f mm; %.1f vértices por grupo)"
          % (tot, len(Kt), ncl, CEL * 100, rhos.mean() * 1000, rhos.max() * 1000, tot / ncl))
    return G


if __name__ == "__main__":
    resumo()
