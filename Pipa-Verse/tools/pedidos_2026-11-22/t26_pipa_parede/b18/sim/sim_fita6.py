# -*- coding: utf-8 -*-
# T26 b18 rev5: todas as simulações da fita com o código final (sim_fita5.Fita5). Os números de ATUAL e do b18 de 15:45 para os
# mesmos casos estão em fita4_paradas.txt, fita4_quinas.txt e fita4_quedas_sem_teto.txt (não mudam).
# Medida = conta da prova em TODOS os vértices dos 3 LODs, em TODOS os quadros.  Uso: python sim_fita6.py [paradas|quinas|quedas|frestas|tudo]
import sys, os, numpy as np
sys.dont_write_bytecode = True
QUAL = sys.argv[1] if len(sys.argv) > 1 else "tudo"
import sim_fita5 as F
T = F.T; S = F.S
from geo import *
G = F.preparar(T.resumo())
print("rev5: folga do certificado %.0f mm, teto %d consultas por cadeia por quadro" % (F.CL * 1000, F.TETO))
CHAO = ((-BIG, -BIG, -BIG), (BIG, 0, BIG)); rz = S.P0[0]
TOT = dict(pior=0.0, folga=np.inf, livres=0.0, casos=0, ruins=0, q=[], qmax=0)

def nova(cena, p, cn=None):
    g = F.Fita5(cena, G); g.p = p.copy(); g.prev = p.copy(); g.ok = p.copy()
    if cn is not None: g.cn = cn.copy(); g.perto = True
    return g

def fecha(g, mm):
    TOT["folga"] = min(TOT["folga"], g.folga_lim); TOT["livres"] = max(TOT["livres"], g.livres_dentro)
    TOT["pior"] = max(TOT["pior"], mm); TOT["casos"] += 1; TOT["ruins"] += mm > 0

def parada(p, cn, cena):
    """Como no jogo: a fita vinha de uma pose conferida limpa (a assentada) e o passo da física a leva para a pose ruim (p, cn).
    Se a pose assentada já está suja neste cenário (o obstáculo "aparece" dentro da fita, como num teleporte), não há pose limpa:
    conta quantos quadros (sem física) a conferência leva para limpar. Devolve (mm no 1º quadro, consultas do pior quadro, quadros até 0, voltou)."""
    g = nova(cena, base.p, base.cn); g.sem_teto = True; g.aplicar(); g.sem_teto = False
    tinha = g.limpo and g.medir()[0] <= 0
    if not tinha: g = nova(cena, p, cn)
    else: g.p = p.copy(); g.cn = cn.copy(); g.t += 1 / 60.
    v0 = g.nvolta; g.aplicar(); m1 = g.medir()[0]; qm = g.tq; n = 0; mm = m1
    while mm > 0 and n < 200: g.t += 1 / 60.; g.aplicar(); mm = g.medir()[0]; qm = max(qm, g.tq); n += 1
    fecha(g, m1 if tinha else mm); PAR.append((tinha, m1, n, g.nvolta > v0, qm, mm)); return m1, qm

PAR = []; HIST = {1: 0, 2: 0, 4: 0, 8: 0}
def resumo_par(nome):
    r = np.array(PAR, float); PAR.clear(); a = r[r[:, 0] > 0]; b = r[r[:, 0] == 0]
    if len(a): print("  %-42s %3d casos vindos de pose limpa: pior %.2f mm no quadro da pose ruim (%d voltaram à pose limpa, %d corrigidos no quadro); pior quadro %d consultas" % (nome, len(a), a[:, 1].max(), a[:, 3].sum(), len(a) - a[:, 3].sum(), a[:, 4].max()), flush=True)
    if len(b): print("  %-42s %3d casos SEM pose limpa (o obstáculo nasce dentro da fita): 1º quadro até %.1f mm; limpa em até %d quadros (mediana %d); no fim %.2f mm; pior quadro %d consultas" % (nome, len(b), b[:, 1].max(), b[:, 2].max(), np.median(b[:, 2]), b[:, 5].max(), b[:, 4].max()), flush=True)

def queda(nome, caixas, inicio, quadros=240):
    cena = Cena(caixas); g = nova(cena, inicio()); mm = []; qs = []
    for q in range(quadros):
        g.quadro(1 / 60.); mm.append(g.medir()[0]); qs.append(g.tq)
    mm = np.array(mm); qs = np.array(qs); suj = np.where(mm > 0)[0]
    fecha(g, mm[1:].max()); TOT["q"].append(qs[1:].mean()); TOT["qmax"] = max(TOT["qmax"], qs[1:].max())
    print("  %-40s fim %6.2f mm | pico (quadros 1 em diante) %6.2f mm | quadro 0: %6.2f mm | último quadro com vértice dentro: %3d | consultas por quadro: média %4.0f, pior %4d (quadro 0: %5d) | ossos sem conferir (certificado) %2.0f%% | voltas à pose limpa %3d, dobras %d, quadros no teto %3d, ossos apertados %d | quadros por teto 1x/2x/4x/8x: %d/%d/%d/%d, em descanso %d"
          % (nome, mm[-1], mm[1:].max(), mm[0], suj.max() if len(suj) else -1, qs[1:].mean(), qs[1:].max(), qs[0], 100.0 * g.pulados / max(1, g.vistos), g.nvolta, g.nfold, g.nteto, int(g.apertado.sum()), g.hist[1], g.hist[2], g.hist[4], g.hist[8], g.ndorme), flush=True)
    for m_ in (1, 2, 4, 8): HIST[m_] += g.hist[m_]

base = S.Fita(Cena([CHAO]), False); base.p = S.reta((0.85, 0, -0.52))(); base.prev = base.p.copy(); base.ok = base.p.copy()
for q in range(150): base.quadro(1 / 60.)
cena0 = Cena([CHAO]); lado = np.cross(base.p[5] - base.p[4], [0, 1., 0]); lado /= np.linalg.norm(lado)

if QUAL in ("paradas", "tudo"):
    print("POSES PARADAS")
    cn = base.cn.copy(); cn[3:7] = lado; parada(base.p, cn, cena0); resumo_par("w1_M-45 reconstituído")
    cn = base.cn.copy(); cn[15:20] = lado; parada(base.p, cn, cena0); resumo_par("fita de pé no meio")
    for nome, cena, sobe in (("60 poses ao acaso no patamar", cena0, 0.0),
                             ("40 poses ao acaso: parede de lado + degrau 12 cm", Cena([CHAO, ((-BIG, -BIG, -BIG), (base.p[:, 0].min() - 0.05, BIG, BIG)), ((-BIG, -BIG, -BIG), (BIG, 0.12, base.p[10, 2] - 0.06))]), 0.17)):
        rng = np.random.default_rng(3); pg = 0.0; n = 0; ng = 0
        for i in range(60 if sobe == 0 else 40):
            cn = base.cn.copy(); p = base.p.copy()
            for k in rng.choice(np.arange(2, S.NB), size=rng.integers(2, 10), replace=False):
                v = rng.normal(size=3); cn[k] = v / np.linalg.norm(v)
            p[1:, 1] = np.maximum(0.045, p[1:, 1] - rng.uniform(0, 0.08, size=S.NB - 1)); p[10:, 1] += sobe
            if sobe and any(cena.checksphere(p[k], 0.04) for k in range(1, S.NB)): continue
            m, _ = parada(p, cn, cena); n += 1; pg = max(pg, m); ng += m > 0
        resumo_par(nome)

if QUAL in ("quinas", "tudo"):
    print("QUINA NO MEIO DO TRECHO, ENTRE AS AMOSTRAS DO b18 (os mesmos 84 casos de fita4_quinas.txt)")
    f0 = S.Fita(cena0, False); f0.p = base.p.copy(); f0.cn = base.cn.copy(); f0.perto = True; f0.rotacoes()
    V = S.pele(f0.p, f0.R, S.Kt, S.Wt, S.Lt); res = {"pino 16 mm": [], "quina de bloco": [], "aresta de degrau": []}; alvos = []
    for k in range(2, S.NB - 1):
        idx = np.where(T.DONO == k)[0]; a = T.amE[k]
        if a is None or not len(idx): continue
        A = S.pele(f0.p, f0.R, a["K"], a["W"], a["L"]); d = np.linalg.norm(V[idx][:, None, :] - A[None], axis=2).min(1)
        d = np.where(V[idx, 1] > 0.02, d, -1)
        for i in np.argsort(-d)[:3]:
            if d[i] > 0.01: alvos.append((k, idx[i]))
    for k, vi in alvos:
        v = V[vi]; topo = v[1] + 0.006
        cenas = [("pino 16 mm", Cena([CHAO, ((v[0] - .008, -1, v[2] - .008), (v[0] + .008, topo, v[2] + .008))]))]
        for sx, sz in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
            mn = [v[0] - 0.004 if sx > 0 else -BIG, -1, v[2] - 0.004 if sz > 0 else -BIG]; mx = [BIG if sx > 0 else v[0] + 0.004, topo, BIG if sz > 0 else v[2] + 0.004]
            cenas.append(("quina de bloco", Cena([CHAO, (mn, mx)])))
        for ax, sg in ((0, 1), (0, -1), (2, 1), (2, -1)):
            mn = [-BIG, -1, -BIG]; mx = [BIG, topo, BIG]
            if sg > 0: mn[ax] = v[ax] - 0.004
            else: mx[ax] = v[ax] + 0.004
            cenas.append(("aresta de degrau", Cena([CHAO, (mn, mx)])))
        for nome, cena in cenas:
            if any(cena.checksphere(f0.p[q], 0.01) for q in range(S.NB)) or any(cena.linecast1(f0.p[q - 1], f0.p[q]) is not None for q in range(1, S.NB)): continue
            a = S.Fita(cena, False); a.p = f0.p.copy(); a.cn = base.cn.copy(); a.perto = True; a.rotacoes()
            if a.medir()[0] <= 0: continue
            res[nome].append(parada(f0.p, base.cn, cena))
    resumo_par("pino, quina de bloco e aresta (84)")

R = S.reta
if QUAL in ("frestas", "tudo"):
    print("FRESTA MAIS ESTREITA QUE A FITA (28 cm), 4 s")
    for L in (0.10, 0.15, 0.20, 0.25):
        par = [CHAO, ((-BIG, -BIG, rz[2] + 0.3), (rz[0] - L / 2, BIG, BIG)), ((rz[0] + L / 2, -BIG, rz[2] + 0.3), (BIG, BIG, BIG))]
        queda("fresta %2.0f cm, fita NASCE dentro (teleporte)" % (L * 100), par, R((0, 0.5, 1)))
        muros = [CHAO, ((-BIG, -BIG, rz[2] + 0.3), (rz[0] - L / 2, 0.30, BIG)), ((rz[0] + L / 2, -BIG, rz[2] + 0.3), (BIG, 0.30, BIG))]
        queda("fresta %2.0f cm entre 2 muros de 30 cm, cai nela" % (L * 100), muros, R((0, 0.75, 1)))
        vala = [((-BIG, -BIG, -BIG), (BIG, 0, rz[2] + 0.5)), ((-BIG, -BIG, rz[2] + 0.5 + L), (BIG, 0, BIG)), ((-BIG, -BIG, -BIG), (BIG, -0.6, BIG))]
        queda("vala %2.0f cm no chão, fita cai por cima" % (L * 100), vala, R((0.25, 0.5, 1)))

if QUAL in ("quedas", "tudo"):
    print("QUEDAS DE 4 s (as mesmas de fita4_quedas_sem_teto.txt)")
    queda("w1_M-45: patamar, fita dobrada", [CHAO], R((0.5, 0.6, -0.6)))
    queda("patamar, fita caindo de pé", [CHAO], R((0.15, 1, 0.1)))
    queda("patamar, fita esticada", [CHAO], R((0, 0, 1)))
    queda("w1_Mdesc: parede de lado", [CHAO, ((-BIG, -BIG, -BIG), (rz[0] - 0.10, BIG, BIG))], R((-0.25, 0.5, 1)))
    queda("parede de frente", [CHAO, ((-BIG, -BIG, rz[2] + 1.2), (BIG, BIG, BIG))], R((0.2, 0.7, 1)))
    DEG = [((-BIG, -BIG, -BIG), (BIG, 0, rz[2] + 0.9)), ((-BIG, -BIG, -BIG), (BIG, -0.45, BIG))]
    queda("degrau (quina), reto", DEG, R((0, 0.3, 1)))
    queda("degrau (quina), diagonal", DEG, R((0.8, 0.3, 1)))
    queda("meio-fio 15 cm na frente", [CHAO, ((-BIG, -BIG, rz[2] + 0.8), (BIG, 0.15, BIG))], R((0.3, 0.8, 1)))
    for H in (0.06, 0.10):
        sobe = [CHAO] + [((-BIG, -BIG, rz[2] + 0.35 + 0.30 * i), (BIG, H * (i + 1), BIG)) for i in range(4)]
        desce = [((-BIG, -BIG, -BIG), (BIG, -H * i, rz[2] + 0.35 + 0.30 * i)) for i in range(5)] + [((-BIG, -BIG, -BIG), (BIG, -H * 5, BIG))]
        queda("patamares %d cm subindo, reto" % (H * 100), sobe, R((0, 0.4, 1)))
        queda("patamares %d cm subindo, diagonal" % (H * 100), sobe, R((0.85, 0.4, 0.55)))
        queda("patamares %d cm descendo, diagonal" % (H * 100), desce, R((0.85, 0.4, 0.55)))
    queda("quina fechada chão+2 paredes", [CHAO, ((-BIG, -BIG, -BIG), (rz[0] - 0.12, BIG, BIG)), ((-BIG, -BIG, rz[2] + 0.6), (BIG, BIG, BIG))], R((-0.1, 0.6, 1)))

if TOT["q"]: print("CUSTO (quadros 1 em diante, por pipa): consultas por quadro: média das médias %.0f, pior quadro %d; quadros por teto 1x/2x/4x/8x: %d/%d/%d/%d" % (np.mean(TOT["q"]), TOT["qmax"], HIST[1], HIST[2], HIST[4], HIST[8]))
print("TOTAL rev5 (%s): %d casos, pior de TODOS os vértices %.2f mm (%d casos > 0); limite do raio dos grupos conferido em todas as chamadas: folga mínima %.2f mm (>= 0 = vale); grupos dados por livres com vértice dentro: %.2f mm"
      % (QUAL, TOT["casos"], TOT["pior"], TOT["ruins"], TOT["folga"] * 1000, TOT["livres"] * 1000))
