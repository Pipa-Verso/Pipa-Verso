# -*- coding: utf-8 -*-
# T26 b18 rev4: todas as simulações da fita com 3 códigos lado a lado:
#   ATUAL = o que está no Assets (sem o b18) | b18 = 765 extremos (o patch de antes) | rev4 = todos os vértices + cápsulas (sim_fita3)
# Medida = a conta da prova em TODOS os vértices dos 3 LODs. Uso: python sim_fita4.py [paradas|quedas|quinas|tudo]
import sys, time, numpy as np
sys.dont_write_bytecode = True
QUAL = sys.argv[1] if len(sys.argv) > 1 else "tudo"
import sim_fita3 as T
S = T.S
from geo import *
G = T.resumo(); amE = T.amE
CHAO = ((-BIG, -BIG, -BIG), (BIG, 0, BIG)); rz = S.P0[0]
TOT = dict(pior=0.0, folga=np.inf, folgacx=np.inf, livres=0.0, casos=0, ruins=0)

def conta(f):
    TOT["folga"] = min(TOT["folga"], f.folga_lim); TOT["folgacx"] = min(TOT["folgacx"], f.folga_cx); TOT["livres"] = max(TOT["livres"], f.livres_dentro)

def nova(cena, p, cn=None, cache=True):
    g = T.Fita3(cena, G, cache); g.p = p.copy(); g.prev = p.copy(); g.ok = p.copy()
    if cn is not None: g.cn = cn.copy(); g.perto = True
    return g

def velha(cena, p, cn=None, patch=False):
    f = S.Fita(cena, patch, amE if patch else None); f.p = p.copy(); f.prev = p.copy(); f.ok = p.copy()
    if cn is not None: f.cn = cn.copy(); f.perto = True
    return f

def parada(nome, p, cn, cena):
    a = velha(cena, p, cn); a.rotacoes(); ma = a.medir()
    b = velha(cena, p, cn, True); b.aplicar(); mb = b.medir()
    g = nova(cena, p, cn); g.aplicar(); mg = g.medir(); conta(g)
    TOT["pior"] = max(TOT["pior"], mg[0]); TOT["casos"] += 1; TOT["ruins"] += mg[0] > 0
    if nome: print("  %-46s ATUAL %6.1f mm (%4d vért.) | b18 %6.2f mm (%3d vért., %4d raios) | rev4 %5.2f mm, %d vért. > 1 mm; %3d esferas, %4d cápsulas, %4d raios, voltas %d"
                   % (nome, ma[0], ma[1], mb[0], mb[1], b.linecasts, mg[0], mg[1], g.cx, g.caps, g.raios, g.voltas), flush=True)
    return ma, mb, mg, b, g

def queda(nome, caixas, inicio, quadros=240):
    if SO_CASOS and not any(x in nome for x in SO_CASOS.split(",")): return
    cena = Cena(caixas); out = []
    for rot in ("ATUAL", "b18", "rev4"):
        if SO_REV4 and rot != "rev4": out.append(((0, 0, 0, 0), 0.0, None, [0])); continue
        f = nova(cena, inicio()) if rot == "rev4" else velha(cena, inicio(), None, rot == "b18")
        pico = 0.0; rq = []; ant = 0; ultimo = -1
        for q in range(quadros):
            f.quadro(1 / 60.)
            if q % 10 == 9 or (rot == "rev4" and q < 30):
                mm = f.medir()[0]; pico = max(pico, mm)
                if mm > 0: ultimo = q
            if rot == "b18": rq.append(f.linecasts - ant); ant = f.linecasts
        if rot == "rev4": print("     rev4: último quadro medido com vértice dentro: %d (-1 = nenhum; medido nos quadros 0–29 e depois de 10 em 10); quadros que bateram no teto de %d consultas: %d" % (ultimo, T.ORC, getattr(f, "nest", 0)), flush=True)
        m = f.medir(); out.append((m, pico, f, rq))
    (ma, pa, _, _), (mb, pb, fb, rq), (mg, pg, g, _) = out; conta(g)
    TOT["pior"] = max(TOT["pior"], mg[0], pg); TOT["casos"] += 1; TOT["ruins"] += max(mg[0], pg) > 0
    print("  %-34s ATUAL fim %5.2f / pico %5.1f mm | b18 %5.2f / %4.1f mm; raios por quadro: média %4d, máx %4d | rev4 %5.2f / %4.1f mm; por quadro: esferas média %3d, máx %3d; cápsulas média %4d, máx %4d; raios média %4d, máx %4d; %3d de %d quadros parados (sem conferir)"
          % (nome, ma[0], pa, mb[0], pb, np.mean(rq), max(rq), mg[0], pg, g.cx / quadros, g.pcx, g.caps / quadros, g.pc, g.raios / quadros, g.pr, g.pulos, quadros), flush=True)
    CUSTO.append((nome, np.mean(rq), max(rq), g.caps / quadros, g.pc, g.raios / quadros, g.pr, g.pulos / quadros, g.cx / quadros, g.pcx))

CUSTO = []; import os; SO_REV4 = os.environ.get("SO_REV4", "") != ""; SO_CASOS = os.environ.get("CASOS", "")
# fita assentada no patamar pelo código atual (a mesma base do sim_fita2)
base = S.Fita(Cena([CHAO]), False); base.p = S.reta((0.85, 0, -0.52))(); base.prev = base.p.copy(); base.ok = base.p.copy()
for q in range(150): base.quadro(1 / 60.)
cena0 = Cena([CHAO]); lado = np.cross(base.p[5] - base.p[4], [0, 1., 0]); lado /= np.linalg.norm(lado)

if QUAL in ("paradas", "tudo"):
    print("POSES PARADAS (as do sim_fita2)")
    cn = base.cn.copy(); cn[3:7] = lado; parada("w1_M-45 reconstituído (c00_03..06 de pé) [log 42]", base.p, cn, cena0)
    cn = base.cn.copy(); cn[15:20] = lado; parada("fita de pé no meio (c00_15..19)", base.p, cn, cena0)
    for nome, cena, sobe in (("60 poses ao acaso no patamar", cena0, 0.0),
                             ("40 poses ao acaso: parede de lado + degrau 12 cm", Cena([CHAO, ((-BIG, -BIG, -BIG), (base.p[:, 0].min() - 0.05, BIG, BIG)), ((-BIG, -BIG, -BIG), (BIG, 0.12, base.p[10, 2] - 0.06))]), 0.17)):
        rng = np.random.default_rng(3); pa = pb = pg = 0.0; n = 0; nb = ng = 0; cp = rr = bx = rb = 0
        for i in range(60 if sobe == 0 else 40):
            cn = base.cn.copy(); p = base.p.copy()
            for k in rng.choice(np.arange(2, S.NB), size=rng.integers(2, 10), replace=False):
                v = rng.normal(size=3); cn[k] = v / np.linalg.norm(v)
            p[1:, 1] = np.maximum(0.045, p[1:, 1] - rng.uniform(0, 0.08, size=S.NB - 1)); p[10:, 1] += sobe
            if sobe and any(cena.checksphere(p[k], 0.04) for k in range(1, S.NB)): continue
            ma, mb, mg, b, g = parada(None, p, cn, cena); n += 1; pa = max(pa, ma[0]); pb = max(pb, mb[0]); pg = max(pg, mg[0]); nb += mb[0] > 0; ng += mg[0] > 0
            cp = max(cp, g.caps); rr = max(rr, g.raios); bx = max(bx, g.cx); rb = max(rb, b.linecasts)
        print("  %-46s %d poses: ATUAL até %.0f mm | b18 até %.2f mm (%d poses > 0) | rev4 até %.2f mm (%d poses > 0); no pior: %d esferas, %d cápsulas, %d raios (b18: %d raios)" % (nome, n, pa, pb, nb, pg, ng, bx, cp, rr, rb), flush=True)

if QUAL in ("quinas", "tudo"):
    # ---- QUINA ENTRANDO NO MEIO DE UM TRECHO, ENTRE DUAS AMOSTRAS: a fita assentada; um vértice que NÃO é amostra do b18 (o mais
    #      longe de todas as amostras do osso dele) recebe (1) um pino fino de 16 mm que sobe do chão até 6 mm acima dele e
    #      (2) a quina de um bloco (canto de parede/degrau) com a ponta 6 mm acima dele, vinda de 4 direções.
    print("QUINA NO MEIO, ENTRE AMOSTRAS (fita assentada no patamar; pose do código atual)")
    f0 = velha(cena0, base.p, base.cn); f0.rotacoes()
    V = S.pele(f0.p, f0.R, S.Kt, S.Wt, S.Lt)
    rng = np.random.default_rng(11); res = {"pino 16 mm": [], "quina de bloco": [], "aresta de degrau": []}
    alvos = []
    for k in range(2, S.NB - 1):
        idx = np.where(T.DONO == k)[0]; a = amE[k]
        if a is None or not len(idx): continue
        A = S.pele(f0.p, f0.R, a["K"], a["W"], a["L"])
        d = np.linalg.norm(V[idx][:, None, :] - A[None], axis=2).min(1)
        d = np.where(V[idx, 1] > 0.02, d, -1)                       # só vértice com espaço para a ponta por baixo dele
        for i in np.argsort(-d)[:3]:
            if d[i] > 0.01: alvos.append((k, idx[i], d[i]))
    print("  %d vértices-alvo em %d ossos, cada um a %.0f–%.0f mm da amostra mais perto" % (len(alvos), len(set(a[0] for a in alvos)), min(a[2] for a in alvos) * 1000, max(a[2] for a in alvos) * 1000))
    for k, vi, d in alvos:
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
            # como no jogo: o Solida já deixou os CENTROS dos ossos fora (só a malha entra): pula o cenário que pega um centro
            if any(cena.checksphere(f0.p[q], 0.01) for q in range(S.NB)) or any(cena.linecast1(f0.p[q - 1], f0.p[q]) is not None for q in range(1, S.NB)): continue
            ma, mb, mg, b, g = parada(None, f0.p, base.cn, cena)
            if ma[0] <= 0: continue
            res[nome].append((ma[0], mb[0], mg[0], g.caps, g.raios, b.linecasts, k, g.cx))
    for nome, r in res.items():
        r = np.array(r)
        if not len(r): print("  %-18s nenhum caso válido" % nome); continue
        print("  %-18s %3d casos com a fita dentro: ATUAL até %5.1f mm | b18 (765 amostras) até %5.2f mm, %3d casos > 0 mm, %3d > 1 mm | rev4 até %.2f mm, %d casos > 0 | rev4 no pior caso: %d esferas, %d cápsulas, %d raios (b18: %d raios)"
              % (nome, len(r), r[:, 0].max(), r[:, 1].max(), (r[:, 1] > 0).sum(), (r[:, 1] > 1).sum(), r[:, 2].max(), (r[:, 2] > 0).sum(), r[:, 7].max(), r[:, 3].max(), r[:, 4].max(), r[:, 5].max()), flush=True)

if QUAL in ("quedas", "tudo"):
    print("QUEDAS DE 4 s (240 quadros; as do sim_fita)")
    R = S.reta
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
    # quina fechada (chão + 2 paredes) e fresta de 20 cm (a fita de 28 cm não cabe deitada)
    queda("quina fechada chão+2 paredes", [CHAO, ((-BIG, -BIG, -BIG), (rz[0] - 0.12, BIG, BIG)), ((-BIG, -BIG, rz[2] + 0.6), (BIG, BIG, BIG))], R((-0.1, 0.6, 1)))
    queda("fresta de 20 cm", [CHAO, ((-BIG, -BIG, rz[2] + 0.3), (rz[0] - 0.10, BIG, BIG)), ((rz[0] + 0.10, -BIG, rz[2] + 0.3), (BIG, BIG, BIG))], R((0, 0.5, 1)))
    c = np.array([x[1:] for x in CUSTO])
    print("CUSTO NAS QUEDAS (por quadro, por pipa): b18 raios média %.0f, pior quadro %d | rev4 esferas média %.0f, pior %d; cápsulas média %.0f, pior %d; raios média %.0f, pior %d; quadros parados %.0f%%"
          % (c[:, 0].mean(), c[:, 1].max(), c[:, 7].mean(), c[:, 8].max(), c[:, 2].mean(), c[:, 3].max(), c[:, 4].mean(), c[:, 5].max(), c[:, 6].mean() * 100))
    np.save("custo_quedas.npy", c)

print("TOTAL rev4: %d casos, pior de TODOS os vértices %.2f mm (%d casos > 0); limites conferidos em todas as chamadas: vértice mais perto de sair da bola livre do osso %.2f mm por dentro, da bola do grupo %.2f mm por dentro (>= 0 = o limite vale); grupos dados por livres (bola ou cápsula) com vértice dentro: %.2f mm"
      % (TOT["casos"], TOT["pior"], TOT["ruins"], TOT["folgacx"] * 1000, TOT["folga"] * 1000, TOT["livres"] * 1000))
