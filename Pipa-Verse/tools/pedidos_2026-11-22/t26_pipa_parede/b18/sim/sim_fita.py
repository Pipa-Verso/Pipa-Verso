# -*- coding: utf-8 -*-
# T26 b18 (revisão): a fita da pipa-modelo (Plastico_azul_laranja, o modelo do caso M do cq11) com a pele de verdade:
# vértices, pesos e ossos lidos dos .glb (LOD0/1/2); física portada de CaudaFisica (Passo, Chao -> ParedeCauda.Solida, Aplicar)
# e o trecho novo do patch (MedirAmostras, PosAmostra, PiorPele, AmostrasCadeia, voltas em Aplicar).
# A medida é a conta da prova (t26_teste.cs PenCauda): TODOS os vértices dos 3 LODs, raio do osso de maior peso até o vértice.
import sys, re, numpy as np
sys.dont_write_bytecode = True
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-22\t26_pipa_parede")
import pesos_glb as G
from geo import *

ESC = 2.138                      # escala da pipa-modelo no jogo (RELATORIO.md, item 2)
ALT = float(sys.argv[2]) if len(sys.argv) > 2 else 0.19   # centro da pipa pousada acima do chão (log: 0,15–0,19 m)
import os
RK = eixo_angulo(np.array([1., 0, 0]), -90 * float(os.environ.get("FRENTE", "1")))   # pipa deitada: frente (+Z do modelo) para cima (1) ou para baixo (-1)
def mundo_pt(x): return x @ RK.T * ESC + np.array([0, ALT, 0])

def carregar(lod):
    js, b = G.ler(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\PipasModelos\FonteGlb\Plastico_azul_laranja_LOD%d.glb" % lod)
    nodes = js["nodes"]; pai = {}
    for i, nd in enumerate(nodes):
        for c in nd.get("children", []): pai[c] = i
    def mund(i):
        M = G.mat_no(nodes[i])
        while i in pai: i = pai[i]; M = G.mat_no(nodes[i]) @ M
        return M
    out = []
    for nd in nodes:
        if "skin" not in nd or "mesh" not in nd: continue
        sk = js["skins"][nd["skin"]]; nomes = [nodes[j].get("name") for j in sk["joints"]]
        Mj = np.array([mund(j) for j in sk["joints"]])
        ibm = G.acc(js, b, sk["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
        for pr in js["meshes"][nd["mesh"]]["primitives"]:
            at = pr["attributes"]
            P = G.acc(js, b, at["POSITION"]); J = G.acc(js, b, at["JOINTS_0"]).astype(int); W = G.acc(js, b, at["WEIGHTS_0"])
            W = W / W.sum(1, keepdims=True)
            # vértice na pose de repouso pela conta da pele (confere que repouso = pose de ligação)
            Ph = np.c_[P, np.ones(len(P))]; rep = np.zeros((len(P), 3))
            for q in range(4): rep += W[:, q, None] * np.einsum("nij,nj->ni", Mj[J[:, q]] @ ibm[J[:, q]], Ph)[:, :3]
            o = np.argsort(-W, axis=1); J = np.take_along_axis(J, o, 1); W = np.take_along_axis(W, o, 1)   # Unity: pesos em ordem decrescente
            out.append(dict(lod=lod, rep=rep, J=J, W=W, nomes=nomes, Mj=Mj, desvio=np.abs(rep - P).max()))
    return out

malhas = sum((carregar(l) for l in (0, 1, 2)), [])
m0 = malhas[0]; nomes = m0["nomes"]; pad = re.compile(r"^c00_(\d\d)$")
ordem = sorted((int(pad.match(n).group(1)), i) for i, n in enumerate(nomes) if pad.match(n)); NB = len(ordem)
P0 = np.array([mundo_pt(m0["Mj"][i][:3, 3]) for _, i in ordem])                                   # ossos em repouso (mundo)
R0 = np.array([RK @ (m0["Mj"][i][:3, :3] / np.linalg.norm(m0["Mj"][i][:3, 0])) for _, i in ordem])
RAIZ = NB                                                                                          # índice do osso "raiz" (fora da cadeia: anda com a pipa)
print("modelo: %d ossos na cadeia c00, trecho %.3f m; malhas com pele: %s; desvio repouso×ligação %.1e" % (NB, np.linalg.norm(P0[1] - P0[0]), [(m["lod"], len(m["rep"])) for m in malhas], max(m["desvio"] for m in malhas)))
for m in malhas:
    mp = {i: k for k, (_, i) in enumerate(ordem)}
    assert [n for n in m["nomes"]] == nomes
    m["K"] = np.vectorize(lambda j: mp.get(j, RAIZ))(m["J"]); m["w"] = mundo_pt(m["rep"])
    Pall = np.r_[P0, [np.zeros(3)]]; Rall = np.r_[R0, [np.eye(3)]]
    m["L"] = np.einsum("nqji,nqj->nqi", Rall[m["K"]], m["w"][:, None, :] - Pall[m["K"]])               # lugar no espaço de cada osso em repouso
Kt = np.concatenate([m["K"] for m in malhas]); Wt = np.concatenate([m["W"] for m in malhas]); Lt = np.concatenate([m["L"] for m in malhas])

def pele(p, R, K, W, L):
    Pall = np.r_[p, [np.zeros(3)]]; Rall = np.r_[R, [np.eye(3)]]
    return np.einsum("nq,nqi->ni", W, Pall[K] + np.einsum("nqij,nqj->nqi", Rall[K], L))

# ---------------------------------------------------------------- MedirLarguras (LOD0, 1 vértice sim 1 não, trecho de osso mais perto)
def medir_larguras():
    offs = []; segs = []; qual = []
    for m in malhas:
        if m["lod"] != 0: continue
        for w in m["w"][::2]:
            ab = P0[1:] - P0[:-1]; t = np.clip(np.einsum("ij,ij->i", w - P0[:-1], ab) / np.einsum("ij,ij->i", ab, ab), 0, 1)
            q = P0[:-1] + ab * t[:, None]; d2 = ((q - w) ** 2).sum(1); k = d2.argmin()
            offs.append(w - q[k]); segs.append(ab[k] / np.linalg.norm(ab[k])); qual.append(k if t[k] < 0.5 else k + 1)
    offs = np.array(offs); segs = np.array(segs); mg = np.linalg.norm(offs, axis=1); i = mg.argmax()
    meia = mg[i]; eixo = offs[i] / meia; espK = np.zeros(NB); esp = 0
    for o, sgm, k in zip(offs, segs, qual):
        nr = np.cross(sgm, eixo)
        if nr @ nr < 1e-6: continue
        e1 = abs(o @ nr / np.linalg.norm(nr)); esp = max(esp, e1); espK[k] = max(espK[k], e1)
    meia = min(meia, 0.25); esp = min(esp, meia)
    return meia, esp, eixo, np.maximum(0.015, np.minimum(espK, 0.25) + 0.04)
MEIA, ESP, EIXO, RCK = medir_larguras()
COMP = np.r_[0, np.linalg.norm(P0[1:] - P0[:-1], axis=1)]
RESTDIR = np.r_[P0[1:] - P0[:-1], [P0[-1] - P0[-2]]]
print("fita: meia-largura %.3f m, meia-espessura %.3f m, raio de colisão dos ossos %.3f–%.3f m" % (MEIA, ESP, RCK[1:].min(), RCK.max()))

# ---------------------------------------------------------------- MedirAmostras (patch): extremos por osso dono, todos os LODs, com pesos
def medir_amostras(ndir, cada=0):
    D = fib(ndir); am = [None] * NB
    dono = np.full(len(Kt), -1)
    for q in (3, 2, 1, 0):
        okq = (Wt[:, q] >= 0.2) & (Kt[:, q] != RAIZ) & (Kt[:, q] > 0); dono = np.where(okq, Kt[:, q], dono)
    for k in range(1, NB):
        idx = np.where(dono == k)[0]
        if len(idx) == 0: continue
        q = (Kt[idx] == k).argmax(1); lv = Lt[idx, q]
        sel = set(np.unique((D @ lv.T).argmax(1)).tolist())
        if cada: sel |= set(range(0, len(idx), cada))
        sel = idx[sorted(sel)]
        am[k] = dict(K=Kt[sel], W=Wt[sel], L=Lt[sel], wd=(Wt[sel] * (Kt[sel] == k)).sum(1), alc=np.linalg.norm(lv, axis=1).max())
    return am, dono
FOLGA = 0.004

class Fita:
    def __init__(self, cena, novo, am=None):
        self.cena = cena; self.novo = novo; self.am = am
        self.p = P0.copy(); self.prev = P0.copy(); self.ok = P0.copy(); self.cn = np.zeros((NB, 3)); self.R = R0.copy(); self.perto = False
        self.linecasts = 0

    def passo(self, h):
        p, prev = self.p, self.prev
        p[0] = P0[0]; prev[0] = p[0]
        vel = (p[1:] - prev[1:]) / h; a = -vel * 5.0 + np.array([0, -9.81, 0])       # pousada: sem vento
        prev[1:] = p[1:]; p[1:] = p[1:] + vel * (h * 0.985) + a * (h * h)
        for it in range(3):
            for k in range(1, NB):
                dv = p[k] - p[k - 1]; ln = np.linalg.norm(dv)
                if ln < 1e-6: continue
                corr = dv * ((ln - COMP[k]) / ln)
                if k == 1: p[k] -= corr
                else: p[k - 1] += corr * .5; p[k] -= corr * .5
        for k in range(1, NB):
            dv = p[k] - p[k - 1]; ln = np.linalg.norm(dv)
            novo = p[k - 1] + dv * (COMP[k] / ln) if ln > 1e-6 else p[k - 1] + np.array([0, -COMP[k], 0])
            prev[k] += (novo - p[k]) * 0.9; p[k] = novo

    def solida(self):
        c = self.cena; p, prev, ok, cn = self.p, self.prev, self.ok, self.cn; perto = MEIA + 0.02
        DIRS = np.array([[0, -1, 0], [0, 1, 0], [-1, 0, 0], [1, 0, 0], [0, 0, 1], [0, 0, -1]], float)
        ok[0] = p[0]
        for k in range(1, NB):
            r = RCK[k]; pa = p[k - 1]; de = ok[k].copy()
            if ((de - p[k]) ** 2).sum() > 4 or c.checksphere(de, r) or c.linecast1(pa, de) is not None: de = pa.copy()
            alvo = p[k].copy(); cnK = np.zeros(3)
            for it in range(3):
                mv = alvo - de; ln = np.linalg.norm(mv)
                if ln < 1e-5: break
                mv /= ln; h = c.spherecast(de, r, mv, ln)
                if h is None: break
                enc = de + mv * max(0, h[2] - 0.002) + h[1] * 0.002; cnK = h[1]
                alvo = enc if it == 2 else enc + proj_plano(alvo - enc, h[1]); de = enc
            for it in range(3):
                hl = c.linecast1(pa, alvo)
                if hl is None: break
                cnK = hl[1]; alvo = hl[0] + hl[1] * min(r, 0.02) + proj_plano(alvo - hl[0], hl[1])
            hl = c.linecast1(pa, alvo)
            if hl is not None: alvo = hl[0] + hl[1] * 0.005; cnK = hl[1]
            if c.checksphere(alvo, perto + r):
                melhor = np.inf; nP = np.zeros(3)
                for d in range(7):
                    dr = DIRS[d] if d < 6 else (-cn[k] if cn[k].any() else DIRS[0])
                    hq = c.linecast1(alvo, alvo + dr * (perto + r))
                    if hq is not None and hq[2] < melhor: melhor = hq[2]; nP = hq[1]
                if not cnK.any(): cnK = nP
                if melhor < r and nP.any():
                    fora = alvo + nP * (r - melhor + 0.002)
                    if c.linecast1(pa, fora) is None: alvo = fora
            d0 = alvo - pa; ln = np.linalg.norm(d0); L = COMP[k]
            if ln > 1e-5 and abs(ln - L) > 0.005:
                nn = cnK if cnK.any() else np.array([0, 1., 0]); tg = proj_plano(d0, nn); tg = tg / np.linalg.norm(tg) if tg @ tg > 1e-8 else np.zeros(3)
                def nz(v): return v / np.linalg.norm(v)
                for cand in (pa + d0 / ln * L, pa + nz(tg + nn * 0.15) * L, pa + nz(tg * 0.5 + nn) * L, pa + nn * L):
                    if not c.checksphere(cand, r * 0.9) and c.linecast1(pa, cand) is None: alvo = cand; break
            if ((alvo - p[k]) ** 2).sum() > 1e-12: prev[k] = (prev[k] + (alvo - p[k])) * 0.2 + alvo * 0.8
            p[k] = alvo.copy(); ok[k] = alvo.copy(); cn[k] = cnK
        self.perto = True

    def rotacoes(self):
        c = self.cena; p = self.p
        for k in range(NB):
            dr = p[k + 1] - p[k] if k < NB - 1 else p[k] - p[k - 1]
            q = de_para(RESTDIR[k], dr) if dr @ dr > 1e-10 else np.eye(3)
            R = q @ R0[k]
            if self.perto and dr @ dr > 1e-10:
                wW = q @ EIXO; nS = self.cn[k if k > 0 else 1].copy()
                if not nS.any() and MEIA > ESP + 0.01:
                    h = c.linecast1(p[k], p[k] + wW * (MEIA + 0.01)) or c.linecast1(p[k], p[k] - wW * (MEIA + 0.01))
                    if h is not None: nS = h[1]
                if nS.any():
                    dN = dr / np.linalg.norm(dr); alvoW = np.cross(nS, dN); wP = proj_plano(wW, dN)
                    if alvoW @ alvoW > 1e-4 and wP @ wP > 1e-6:
                        if wP @ alvoW < 0: alvoW = -alvoW
                        R = de_para(wP, alvoW) @ R; self.cn[k] = nS
            self.R[k] = R

    def pior_pele(self, k):
        a = self.am[k]; W = pele(self.p, self.R, a["K"], a["W"], a["L"]); self.linecasts += len(W)
        hit, pt, n, t = self.cena.linecast(self.p[k], W); prof = np.where(hit, np.einsum("ij,ij->i", pt - W, n), 0)
        i = prof.argmax(); return (prof[i], n[i], a["wd"][i]) if prof[i] > 0 else (0.0, None, 1.0)

    def amostras_cadeia(self):
        c = self.cena; mexeu = False
        for k in range(1, NB):
            if self.am[k] is None or not c.checksphere(self.p[k], self.am[k]["alc"] + 0.03): continue
            c0 = self.p[k].copy(); pior, nP, wP = self.pior_pele(k)
            for it in range(10):
                if pior <= 0: break
                q = self.p[k] + nP * ((pior + FOLGA) / max(wP, 0.5))
                if c.linecast1(self.p[k - 1], q) is not None or c.checksphere(q, 0.003): break
                self.p[k] = q; pior, nP, wP = self.pior_pele(k)
            if not np.array_equal(self.p[k], c0):
                self.prev[k] = (self.prev[k] + (self.p[k] - c0)) * 0.2 + self.p[k] * 0.8; self.ok[k] = self.p[k].copy(); mexeu = True
        return mexeu

    def aplicar(self):
        self.voltas = 0
        while True:
            self.rotacoes()
            if not self.novo or self.voltas >= 6 or not self.amostras_cadeia(): break
            self.voltas += 1

    def quadro(self, dt):
        self.passo(dt); self.solida(); self.aplicar()

    def medir(self):
        """conta da prova, em TODOS os vértices dos 3 LODs: (pior mm, vértices dentro, o mais fundo dentro mm, osso do pior)."""
        V = pele(self.p, self.R, Kt, Wt, Lt); top = Kt[:, 0]
        O = np.where((top == RAIZ)[:, None], P0[0], self.p[np.minimum(top, NB - 1)])
        pen = penetracao(self.cena, O, V); d = self.cena.dentro(V); i = pen.argmax()
        return pen[i] * 1000, int((pen > 0.001).sum()), d.max() * 1000, int(top[i])

def cenario(nome, caixas, inicio, quadros=None, modos=None):
    global NCEN
    NCEN += 1
    if SO and NCEN not in SO: return
    quadros = quadros or QUADROS
    import time; t0 = time.time()
    cena = Cena(caixas); res = {}
    for rot, novo, am in modos:
        f = Fita(cena, novo, am); f.p = inicio(); f.prev = f.p.copy(); f.ok = f.p.copy()
        pico = 0; vmax = 0
        for q in range(quadros):
            f.quadro(1 / 60.)
            if q % 10 == 9: pico = max(pico, f.medir()[0])
            vmax = max(vmax, f.voltas)
        m = f.medir(); vel = np.linalg.norm(f.p - f.prev, axis=1).max() * 60
        res[rot] = m
        print("  %-34s %-26s fim: pior %6.2f mm, %4d vértices > 1 mm, osso c00_%02d | pico na queda %6.1f mm | vel. final %.3f m/s, voltas máx %d, raios/quadro %d"
              % (nome, rot, m[0], m[1], m[3], pico, vel, vmax, f.linecasts // quadros), flush=True)
    return res

NCEN = 0; SO = [int(x) for x in sys.argv[3].split(",")] if len(sys.argv) > 3 else []; QUADROS = int(sys.argv[4]) if len(sys.argv) > 4 else 240
def reta(direcao):
    d = np.array(direcao, float); d /= np.linalg.norm(d)
    def f():
        p = np.zeros((NB, 3)); p[0] = P0[0]
        for k in range(1, NB): p[k] = p[k - 1] + d * COMP[k]
        return p
    return f

if __name__ == "__main__":
    qual = sys.argv[1] if len(sys.argv) > 1 else "tudo"
    amE, dono = medir_amostras(200); amD, _ = medir_amostras(200, 8)
    n_am = [len(a["K"]) for a in amE if a]; n_amD = [len(a["K"]) for a in amD if a]
    print("amostras por osso (226 direções): média %.0f, máx %d, total %d de %d vértices; + 1 a cada 8: média %.0f, total %d; vértices sem dono (só raiz/osso 0): %d"
          % (np.mean(n_am), max(n_am), sum(n_am), len(Kt), np.mean(n_amD), sum(n_amD), (dono < 0).sum()))
    modos = [("cq11 (sem o patch)", False, None), ("patch (extremos+pesos)", True, amE)]
    if qual == "denso": modos.append(("patch (extremos + 1/8)", True, amD))
    CHAO = ((-BIG, -BIG, -BIG), (BIG, 0, BIG)); rz = P0[0]
    print("raiz da fita em %s (pipa pousada a %.2f m)" % (np.round(rz, 3), ALT))
    # w1_M-45: pipa pousada no patamar (Vila_Patamares_pedra, topo n=(0,1,0)); a fita cai dobrada para o lado da pipa e amontoa perto da raiz (osso c00_04)
    cenario("w1_M-45: patamar, fita dobrada", [CHAO], reta((0.5, 0.6, -0.6)), modos=modos)
    cenario("patamar, fita caindo de pé", [CHAO], reta((0.15, 1, 0.1)), modos=modos)
    cenario("patamar, fita esticada", [CHAO], reta((0, 0, 1)), modos=modos)
    # w1_Mdesc: a fita cai junto da parede (Casa_G82_Paredes, n=(1,0,0)): vértice a 0,13 m do osso c00_17 entrou 16 mm
    cenario("w1_Mdesc: parede de lado", [CHAO, ((-BIG, -BIG, -BIG), (rz[0] - 0.10, BIG, BIG))], reta((-0.25, 0.5, 1)), modos=modos)
    cenario("parede de frente", [CHAO, ((-BIG, -BIG, rz[2] + 1.2), (BIG, BIG, BIG))], reta((0.2, 0.7, 1)), modos=modos)
    # degrau: a fita cai por cima da quina (reta e na diagonal) e quina fechada chão+parede
    cenario("degrau (quina), reto", [((-BIG, -BIG, -BIG), (BIG, 0, rz[2] + 0.9)), ((-BIG, -BIG, -BIG), (BIG, -0.45, BIG))], reta((0, 0.3, 1)), modos=modos)
    cenario("degrau (quina), diagonal", [((-BIG, -BIG, -BIG), (BIG, 0, rz[2] + 0.9)), ((-BIG, -BIG, -BIG), (BIG, -0.45, BIG))], reta((0.8, 0.3, 1)), modos=modos)
    cenario("meio-fio 15 cm na frente", [CHAO, ((-BIG, -BIG, rz[2] + 0.8), (BIG, 0.15, BIG))], reta((0.3, 0.8, 1)), modos=modos)
    # patamares baixos (Vila_Patamares_pedra): degraus de H cm subindo e descendo a partir da pipa; a fita cai atravessada neles
    for H in (0.06, 0.10):
        sobe = [CHAO] + [((-BIG, -BIG, rz[2] + 0.35 + 0.30 * i), (BIG, H * (i + 1), BIG)) for i in range(4)]
        desce = [((-BIG, -BIG, -BIG), (BIG, -H * i, rz[2] + 0.35 + 0.30 * i)) for i in range(5)] + [((-BIG, -BIG, -BIG), (BIG, -H * 5, BIG))]
        cenario("patamares %d cm subindo, reto" % (H * 100), sobe, reta((0, 0.4, 1)), modos=modos)
        cenario("patamares %d cm subindo, diagonal" % (H * 100), sobe, reta((0.85, 0.4, 0.55)), modos=modos)
        cenario("patamares %d cm descendo, diagonal" % (H * 100), desce, reta((0.85, 0.4, 0.55)), modos=modos)
