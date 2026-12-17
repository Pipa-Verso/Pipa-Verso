# -*- coding: utf-8 -*-
# T26 b18 rev6 (24/11/2026): rev5 mais
#  D. CÁPSULA DO OSSO (fase larga que resolve quase tudo com 1 consulta por osso):
#     no espaço do osso dono k o eixo u (direção do osso em repouso) é fixo; para todo vértice v do osso, a parte rígida T_k(v) fica
#     no cilindro de eixo u, de aMin a aMax, raio rho (medidos na malha em repouso; não mudam com a pose nem com o giro em volta do eixo).
#     pos_v = T_k(v) + soma_{j != k} w_vj (T_j(v) - T_k(v))  =>  |pos_v - T_k(v)| <= delta = soma_j Wmax_j * max_cantos |T_j(c) - T_k(c)|
#     (diferença de duas transformações rígidas é afim; a norma de uma função afim numa caixa é máxima num canto: 8 contas por osso j).
#     Logo todo vértice do osso está na cápsula C_k = (osso + u*aMin, osso + u*aMax, rho + delta); o osso está no eixo (aMin <= 0 <= aMax);
#     a cápsula é convexa => todos os raios osso->vértice estão nela. 1 CheckCapsule falso => o osso inteiro conferido (conta da prova = 0).
#     Com +CL de folga livre => certificado (não confere de novo até alguém andar a folga).
#     Só o osso cuja cápsula toca algo cai na conferência por grupos/vértices da rev4.
#     Para a cápsula caber, o osso colide (Solida) com raio >= rho + CL + 2 cm.
#  E. POSE DE PARTIDA: depois de um teleporte (Reiniciar), se a pose de repouso está atravessada no cenário, a cadeia é recolocada
#     osso a osso numa direção em que a cápsula do osso está livre (1ª: a do trecho anterior — fita reta; depois a de repouso, 8
#     horizontais, para cima, 8 inclinadas). Fica provada fora do cenário ANTES de ser desenhada: o quadro 0 já sai limpo.
import sys, os, numpy as np
sys.dont_write_bytecode = True
import sim_fita5 as F
T = F.T; S = F.S
from geo import *
NB = S.NB; RAIZ = S.RAIZ; CL = F.CL
MARGEM_RC = float(os.environ.get('MRC', '0.05')); MARGEM_ASSENTAR = 0.02
H8 = [np.array([np.cos(a), 0, np.sin(a)]) for a in np.arange(8) * np.pi / 4]
def _el(h, g): a = np.radians(g); return h * np.cos(a) + np.array([0, np.sin(a), 0])
CAND = H8 + [_el(h, 12) for h in H8] + [_el(h, 25) for h in H8] + [np.array([0, 1., 0])] + [_el(h, 45) for h in H8]


def preparar(G):
    F.preparar(G); Pall = np.r_[S.P0, [np.zeros(3)]]; Rall = np.r_[S.R0, [np.eye(3)]]
    for k in range(1, NB):
        g = G[k]
        if g is None: continue
        q = (g["K"] == k).argmax(1); lv = g["L"][np.arange(len(q)), q]                       # lugar no espaço do dono
        u = S.R0[k].T @ (S.RESTDIR[k] / np.linalg.norm(S.RESTDIR[k])); a = lv @ u
        g["u"] = u; g["amin"] = min(0.0, a.min()); g["amax"] = max(0.0, a.max()); g["rho"] = float(np.linalg.norm(lv - a[:, None] * u, axis=1).max())
        wf = np.zeros((len(lv), NB + 1)); np.add.at(wf, (np.arange(len(lv))[:, None], g["K"]), g["W"]); outros = []
        for j in np.where(wf.max(0) > 0)[0]:
            if j == k: continue
            m_ = wf[:, j] > 0; a_, b_ = lv[m_].min(0), lv[m_].max(0)
            ck = np.array([[(a_, b_)[(c >> e) & 1][e] for e in range(3)] for c in range(8)])
            cw = Pall[k] + ck @ Rall[k].T; cj = (cw - Pall[j]) @ Rall[j]
            outros.append((j, wf[:, j].max(), ck, cj))
        g["outros"] = outros; g["wmin"] = float(wf[:, k].min()); g["lv"] = lv
    return G


class Fita7(F.Fita5):
    def __init__(self, cena, G, teto=F.TETO):
        F.Fita5.__init__(self, cena, G, teto)
        if LARGO:      # rev6: todo osso com raio de colisão largo (a fita pousava a ~3 cm). rev7 (padrão): raio da rev5
            for k in range(1, NB):
                if G[k] is not None: self.rc[k] = max(S.RCK[k], G[k]["rho"] + CL + MARGEM_RC)
        self.emp = np.zeros(NB, bool); self.dorm = np.zeros(NB, bool); self.quieto = np.zeros(NB, int); self.dormT = np.zeros(NB)
        self.ultimo = self.p.copy(); self.limpoCn = self.cn.copy(); self.nsono = 0; self.nigual = 0
        # rev9 PROMOÇÃO: todo osso começa com o raio LARGO (cápsula livre = 1-2 consultas, nunca entra); encostado, passa a FINO
        # (pousa pela pele) aos poucos: no máximo NATIVO ossos finos acordados ao mesmo tempo; fino apoiado e quieto dorme
        self.fino = np.zeros(NB, bool); self.rcL = np.array([max(S.RCK[k], G[k]["rho"] + CL + MARGEM_RC) if G[k] is not None else S.RCK[k] for k in range(NB)])
        if PROMO: self.rc = self.rcL.copy()
        if RCFINO > 0 and not PROMO: self.rc = np.minimum(self.rc, RCFINO)      # rev8: raio de colisão fino de verdade (o da rev5 chega a 18 cm)
        self.alcmax = max(G[k]["alc"] for k in range(1, NB) if G[k] is not None)
        self.novo = True; self.nassent = 0; self.qassent = 0; self.ncap = 0; self.nexato = 0; self.folga_cap = np.inf

    def apertar(self, k):
        if not LARGO: F.Fita5.apertar(self, k)     # rev7: só o osso em vão mais estreito que a fita fica com raio largo (como na rev5)

    def capsula(self, k):
        g = self.G[k]; Pall = np.r_[self.p, [np.zeros(3)]]; Rall = np.r_[self.R, [np.eye(3)]]; d1 = 0.0; emax = 0.0
        for j, wmax, ck, cj in g["outros"]:
            e = np.linalg.norm((Pall[j] + cj @ Rall[j].T) - (self.p[k] + ck @ self.R[k].T), axis=1).max(); d1 += wmax * e; emax = max(emax, e)
        delta = min(d1, (1 - g["wmin"]) * emax) + T.EPS_R
        ax = self.R[k] @ g["u"]; A = self.p[k] + ax * g["amin"]; B = self.p[k] + ax * g["amax"]; r = g["rho"] + delta
        # confere o limite: nenhum vértice do osso fora da cápsula
        W = S.pele(self.p, self.R, g["K"], g["W"], g["L"]); t = np.clip((W - A) @ (B - A) / max(1e-12, (B - A) @ (B - A)), 0, 1)
        self.folga_cap = min(self.folga_cap, float((r - np.linalg.norm(W - (A + t[:, None] * (B - A)), axis=1)).min()))
        return A, B, r, W

    def toca(self, A, B, r):
        self.q(1); return bool(T.checkcapsule(self.cena, A, B[None], np.array([r]))[0])

    def amostras_cadeia(self):
        c = self.cena; mexeu = False; self.sobra = 0.0; self.estourou = False; self.preso = -1
        for passo in range(NB - 1):
            k = 1 + (self.retomar - 1 + passo) % (NB - 1)
            if self.G[k] is None: continue
            if self.estouro(): self.retomar = k; self.estourou = True; break
            self.vistos += 1
            if DORME and self.limpo and self.igual(k): self.pulados += 1; self.nigual += 1; continue      # rev9: mesma pose já provada
            if self.cert[k] > 0 and self.t - self.certT[k] < F.VENCE + 0.02 * k and self.andou(k) < self.cert[k]: self.pulados += 1; continue
            A, B, r, W = self.capsula(k); self.ncap += 1
            if not self.toca(A, B, r + CL): self.certificar(k, CL); continue
            if not self.toca(A, B, r):
                self.livres_dentro = max(self.livres_dentro, float(penetracao(c, np.repeat(self.p[k][None], len(W), 0), W).max()))
                self.certificar(k, -1.0); continue
            self.nexato += 1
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
                self.prev[k] = (self.prev[k] + (self.p[k] - c0)) * 0.2 + self.p[k] * 0.8; self.ok[k] = self.p[k].copy(); mexeu = True; self.emp[k] = True
            if inc: self.retomar = k; self.estourou = True; self.cert[k] = -1; break
            if pior > 0 or op:
                self.sobra = max(self.sobra, pior, 1e-9); self.cert[k] = -1
                if self.preso < 0 or k < self.preso: self.preso = k
                continue
            self.certificar(k, CL if cert else -1.0)
        return mexeu

    # ------------------------------------------------------------------ E. pose de partida
    def par(self, j): return self.G[j] if self.G[j] is not None else self.G[min(j + 1, NB - 1)]

    # rev6b: F. NADA É DESENHADO SEM PROVA. Depois de um Reiniciar/teleporte a fita fica OCULTA (renderer desligado) até o 1º
    #        quadro em que a conferência fecha (pose provada limpa). As consultas da pose de partida contam no quadro (xq).
    #        Se um osso não acha direção livre, a busca para ali (custo limitado) e a fita segue oculta até a conferência limpar.
    provar = False; oculta = False; nocultos = 0; falhou = 0; xq = 0

    def livre_em(self, j, d):
        g = self.par(j); self.qassent += 1; self.xq += self.w; self.ntestes += 1
        return not T.checkcapsule(self.cena, self.p[j] + d * g["amin"], (self.p[j] + d * g["amax"])[None], np.array([g["rho"] + CL + MARGEM_ASSENTAR]))[0]

    def suja_de_partida(self):
        """alguma cápsula de osso (direção atual) toca o cenário?"""
        for j in range(NB):
            d = self.p[j + 1] - self.p[j] if j < NB - 1 else self.p[j] - self.p[j - 1]
            if not self.livre_em(j, d / np.linalg.norm(d)): return True
        return False

    def assentar(self):
        dprev = None; falhou = False
        for k in range(1, NB):
            j = k - 1; r0 = S.RESTDIR[j] / np.linalg.norm(S.RESTDIR[j])
            lista = ([dprev] if dprev is not None else []) + [r0] + CAND; achou = None
            if not falhou:
                for d in lista:
                    if not self.livre_em(j, d): continue
                    self.qassent += 1; self.xq += self.w; self.ntestes += 1
                    if self.cena.linecast1(self.p[j], self.p[j] + d * S.COMP[k]) is None: achou = d; break
                if achou is None: falhou = True; k0 = k
            if achou is None and ZIG and k0 >= 2:
                # rev6d: sem direção livre daqui em diante: o resto da fita fica DOBRADO em zigue-zague sobre o último trecho provado
                # livre (os dois ossos anteriores), em vez de seguir reto para dentro do vão
                self.p[k] = self.p[k0 - 2] if (k - k0) % 2 == 0 else self.p[k0 - 1]; continue
            if achou is None: achou = lista[0]
            self.p[k] = self.p[j] + achou * S.COMP[k]; dprev = achou
        if not falhou and not self.livre_em(NB - 1, dprev): falhou = True
        self.falhou += falhou
        self.prev = self.p.copy(); self.ok = self.p.copy(); self.cn[:] = 0; self.cert[:] = -1; self.nassent += 1

    # rev8: LISTA de colisores próximos. w = custo de 1 teste em "consultas de cena equivalentes" (1 sem lista)
    w = 1.0; ncena = 0; ntestes = 0; nprox = 0; proxmax = 0

    def q(self, n):
        self.gasto += n * self.w; self.tq += n * self.w; self.total += n; self.ntestes += n

    def aplicar(self):
        if not LISTA: return self._aplicar7()
        # 1 consulta de cena por quadro: esfera na raiz com raio = comprimento da cadeia + alcance dos vértices + margem; contém a
        # cadeia em qualquer pose (também a pose de partida refeita), todos os vértices e todas as cápsulas/raios conferidos
        c0 = self.cena; cen = self.p[0]; rad = float(np.sum(S.COMP[1:])) + self.alcmax + 0.30
        d = np.linalg.norm(np.maximum(np.maximum(c0.mn - cen, cen - c0.mx), 0), axis=1); idx = np.where(d <= rad)[0]
        self.nprox = len(idx); self.proxmax = max(self.proxmax, len(idx)); self.w = PESO * len(idx)
        if len(idx): self.cena = Cena(list(zip(c0.mn[idx], c0.mx[idx])))
        try: self._aplicar7()
        finally: self.cena = c0
        self.tq += 1; self.ncena += 1; self.pq = max(self.pq, self.tq)

    def partida_suja(self):
        """rev6c: a pose de partida só é refeita se está MESMO atravessada: a conferência de todo quadro (cápsula do osso -> grupos ->
        vértices), sem empurrar nada; para no 1º osso com vértice dentro ou no teto (não provou = refaz)."""
        self.rotacoes(); self.gasto = 0; self.tq = 0
        for k in range(1, NB):
            if self.G[k] is None: continue
            if self.gasto > PART_EXATO: return True      # rev6d: orçamento da prova da pose de partida
            A, B, r, W = self.capsula(k); self.ncap += 1
            if not self.toca(A, B, r + CL): self.certificar(k, CL); continue
            if not self.toca(A, B, r): continue
            pior, nP, wP, cert, inc, op = self.pior5(k)
            if inc or pior > 0: return True
        return False

    def igual(self, k):
        """rev9: os ossos que puxam os vértices do osso k (e o seguinte, que dá a direção do último) estão exatamente onde estavam no
        último quadro provado limpo, com as mesmas rotações => os vértices são os mesmos => nada a conferir."""
        g = self.G[k]; a = g["jmin"]; b = min(g["jmax"] + 2, NB)
        return np.array_equal(self.p[a:b], self.limpoP[a:b]) and np.array_equal(self.R[a:b], self.limpoR[a:b])

    def _aplicar7(self):
        self.xq = 0
        if DORME:
            self.emp[:] = False
            if self.limpo and self.dorm.any():
                d = np.linalg.norm(self.p - self.limpoP, axis=1)
                fica = self.dorm & (d < WAKE) & (self.t - self.dormT < DORME_VENCE); fica[0] = False
                self.quieto[self.dorm & ~fica] = 0; self.dorm = fica
                self.p[fica] = self.limpoP[fica]; self.prev[fica] = self.limpoP[fica]; self.ok[fica] = self.limpoP[fica]; self.cn[fica] = self.limpoCn[fica]
                self.nsono += int(fica.sum())
            if PROMO:
                at = int((self.fino & ~self.dorm).sum())
                if at < NATIVO:
                    cand = np.where(~self.fino & (np.abs(self.cn).sum(1) > 0))[0]; cand = cand[cand >= 1][:min(NPROM, NATIVO - at)]
                    self.fino[cand] = True; self.rc[cand] = RCFINO; self.cert[cand] = -1
        if self.novo:
            self.novo = False; self.provar = True; self.nprov = 0
            suja = self.partida_suja(); self.xq += self.tq
            if suja: self.assentar()
            # rev6d: o quadro do Reiniciar tem um orçamento só (prova da partida + pose refeita + conferência); se a conferência não
            # fecha nele, a cauda fica oculta e continua no quadro seguinte
            teto0 = self.teto; self.teto = max(PART_MIN, PART_QUADRO - self.xq)
            try: F.Fita5.aplicar(self)
            finally: self.teto = teto0
        else: F.Fita5.aplicar(self)
        if DORME and self.limpo and not self.estourou and self.preso < 0 and self.sobra <= 0 and np.array_equal(self.limpoP, self.p):
            # quadro fechado limpo: quem está apoiado e quieto há 3 quadros dorme
            mov = np.linalg.norm(self.p - self.ultimo, axis=1); self.ultimo = self.p.copy(); self.limpoCn = self.cn.copy()
            ap = self.emp | (np.abs(self.cn).sum(1) > 0) | self.dorm
            self.quieto = np.where(ap & (mov < QUIETO), self.quieto + 1, 0)
            nv = (self.quieto >= 3) & ~self.dorm; nv[0] = False; self.dormT[nv] = self.t; self.dorm |= nv
        self.tq += self.xq; self.pq = max(self.pq, self.tq)
        if self.mul > MULMAX: self.mul = MULMAX
        if self.provar:
            self.nprov += 1
            if self.limpo or self.nprov >= OCULTA_MAX: self.provar = False; self.oculta = False
            else: self.oculta = True; self.nocultos += 1


MULMAX = int(os.environ.get("MULMAX", "8")); LARGO = os.environ.get("LARGO", "0") == "1"; PROMO = os.environ.get("PROMO", "0") == "1"; NATIVO = int(os.environ.get("NATIVO", "4")); NPROM = int(os.environ.get("NPROM", "2"))
DORME = os.environ.get("DORME", "0") == "1"; WAKE = float(os.environ.get("WAKE", "0.003")); QUIETO = float(os.environ.get("QUIETO", "0.003")); DORME_VENCE = 5.0
RCFINO = float(os.environ.get("RCFINO", "0")); LISTA = os.environ.get("LISTA", "0") == "1"; PESO = float(os.environ.get("PESO", "0.16")); OCULTA_MAX = 30; PART_EXATO = 100; PART_QUADRO = 260; PART_MIN = 60; ZIG = os.environ.get("ZIG", "1") == "1"
