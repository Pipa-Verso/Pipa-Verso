# -*- coding: utf-8 -*-
# T26 b19 — simulação CURTA só do ponto novo: osso apoiado DEITA e passa ao raio fino sem a largura descer no piso.
# Mesmas contas do patch (b19/aplicar.py, CaudaFisica: MedirOssos, Chao, Aplicar) e do ParedeCauda.Solida do jogo, sobre o cenário de
# caixas do b18/sim/geo.py (Linecast, SphereCast, CheckSphere). A pele é uma fita torcida em hélice com pesos lineares entre 2 ossos.
#   python sim_deitar.py CENA [largo] [diag]   CENA = plano | degrau | parede | vao
#       largo = nunca deita (referência: flutua)      diag = estado dos ossos nos 20 quadros antes da pior penetração
# Mede: penetração da pele (todos os vértices, TODOS os quadros) e a folga por trecho no fim (quantos <= 8 mm).
import sys, os
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "b18", "sim"))
from geo import Cena, eixo_angulo, de_para, proj_plano   # noqa: E402

NB, L, HW, TH, VOLTAS = 29, 0.168, 0.11, 0.002, 2.0     # 28 trechos de 0,168 m; meia-largura 11 cm; 2 voltas de torção na fita
PELE, PERTO_APOIO, T_SEM_APOIO, BLOQUEIO, MESMO_PLANO, ASSENTA = 0.004, 0.02, 0.2, 0.5, 0.97, 0.02
SOBE, SOME = float(os.environ.get('B19_SOBE', 1.0)), 0.03     # subida do raio por quadro (1 = na hora); queda do nível do apoio (m) que vale como 'o apoio sumiu' (borda)
FOLGA_ENTRA, BLOQ_MAX, T_FIRME = float(os.environ.get('B19_FOLGA', 0.0)), float(os.environ.get('B19_BLOQ', 0.5)), 1.0     # para ENTRAR no fino a caixa tem 3 cm a mais; saiu antes de 1 s deitado = a espera dobra (até 4 s)
ARRASTO, AMORTECE, PASSO = 5.0, 0.985, 1 / 45.0
G = np.array([0, -9.81, 0.0]); UP = np.array([0, 1.0, 0]); Z3 = np.zeros(3)
DIRS = [np.array(d, float) for d in ((0, -1, 0), (0, 1, 0), (-1, 0, 0), (1, 0, 0), (0, 0, 1), (0, 0, -1))]
CHAO = ((-50, -5, -50), (50, 0, 50))
# cena: caixas, raiz, direção em que a fita começa esticada, vento(t), duração
CENAS = {
    "plano": ([CHAO], (0, 0.30, 0), (1, 0, 0), None, 5.0),
    "degrau": ([CHAO, ((2.0, 0, -50), (50, 0.3, 50))], (0, 0.60, 0), (1, 0, 0), None, 5.0),     # patamar 30 cm acima, a 2 m da raiz
    # degrau com a raiz PRESA em cima do patamar: a fita desce a quina e segue pelo piso de baixo (sem atrito, a do "degrau" escorrega
    # inteira do patamar e amontoa ao pé dele: é passagem, não repouso)
    "degrau_preso": ([CHAO, ((2.0, 0, -50), (50, 0.3, 50))], (3.0, 0.90, 0), (-1, 0, 0), None, 5.0),
    # parede de lado: a fita sai esticada para longe da parede, a 3 m de altura, e o vento (6 m/s) a joga CONTRA a parede (a 30 cm da
    # raiz); aos 3 s o vento para e ela escorre pela parede até o pé (quina chão x parede)
    "parede": ([CHAO, ((-50, 0, 1.0), (50, 8, 2.0))], (0, 3.0, 0.7), (0, 0, -1), lambda t: np.array([0, 0, 6.0]) if t < 3 else Z3, 7.0),
    "vao": ([((-50, -5, -50), (50, 0, -0.1)), ((-50, -5, 0.1), (50, 0, 50)), ((-50, -6, -50), (50, -1, 50))], (0, 0.30, 0), (1, 0, 0), None, 5.0),   # vão de 20 cm
}


def un(v):
    n = np.linalg.norm(v); return v / n if n > 1e-12 else Z3.copy()


# ------------------------------------------------------------------ pele em repouso (pendurada reta para baixo, torcida)
S = np.array([0, -1.0, 0]); rest = np.array([[0, -k * L, 0] for k in range(NB)], float)
verts, VJ, VW = [], [], []
for k in range(NB - 1):
    for t in (0, .25, .5, .75) + ((1,) if k == NB - 2 else ()):
        th = 2 * np.pi * VOLTAS * (k + t) / (NB - 1); e = np.array([np.cos(th), 0, np.sin(th)]); nr = np.cross(S, e)
        for u in (-1, -.5, 0, .5, 1):
            for z in (-1, 1):
                verts.append(rest[k] + S * t * L + e * u * HW + nr * z * TH); VJ.append((k, k + 1)); VW.append((1 - t, t))
verts = np.array(verts); VJ = np.array(VJ); VW = np.array(VW); NV = len(verts)
D0 = verts - rest[VJ[:, 0]]; D1 = verts - rest[VJ[:, 1]]; PRINC = np.where(VW[:, 0] >= VW[:, 1], VJ[:, 0], VJ[:, 1])


def medir():
    """CaudaFisica.MedirOssos."""
    meia = np.zeros(NB); eixo = np.zeros((NB, 3)); alc = np.zeros(NB); rig = np.zeros(NB); mis = np.zeros(NB)
    for v in range(NV):
        i = PRINC[v]; pp = proj_plano(verts[v] - rest[i], S); m = np.linalg.norm(pp)
        pm = m * VW[v].max()      # peso × afastamento: o vértice mais largo JUNTO do osso
        if pm > meia[i] and m > 1e-6: meia[i] = pm; eixo[i] = pp / m
    for k in range(1, NB):
        if not eixo[k].any(): eixo[k] = un(proj_plano(eixo[k - 1], S))
    for k in range(NB - 2, -1, -1):
        if not eixo[k].any(): eixo[k] = un(proj_plano(eixo[k + 1], S))
    for k in range(1, NB):
        if eixo[k] @ eixo[k - 1] < 0: eixo[k] = -eixo[k]
    dn = [np.linalg.norm(D0, axis=1), np.linalg.norm(D1, axis=1)]; DD = VW[:, 0] * dn[0] + VW[:, 1] * dn[1]
    for v in range(NV):
        for j in (0, 1):
            if VW[v, j] > 0.01: alc[VJ[v, j]] = max(alc[VJ[v, j]], DD[v])
    for v in range(NV):
        b = [(D0[v] @ np.cross(S, eixo[VJ[v, 0]])), (D1[v] @ np.cross(S, eixo[VJ[v, 1]]))]
        B = abs(VW[v, 0] * b[0] + VW[v, 1] * b[1])
        for j in (0, 1):
            p = VW[v, j]
            if p <= 0.01: continue
            o = 1 - j; falta = VW[v, o] * (dn[o][v] - alc[VJ[v, o]])
            i = VJ[v, j]; rig[i] = max(rig[i], abs(b[j]) + max(0, falta) / p); mis[i] = max(mis[i], B)
    al = np.minimum(alc, 0.3)
    largo = al + PELE; finoR = np.minimum(rig, al) + PELE; fino = np.minimum(np.minimum(mis, rig), al) + PELE
    return largo, finoR, fino, eixo, (largo - finoR > 0.01)


CONT = {"comp": 0, "comp_sobe": 0}


def solida(cena, p, prev, ok, cn, rU, perto, comp):
    """ParedeCauda.Solida (PipaParede.cs:568), sem o CheckBox de longe."""
    n = len(p); ok[0] = p[0]
    for k in range(1, n):
        r = rU[k]; pa = p[k - 1]; de = ok[k].copy()
        if np.linalg.norm(de - p[k]) > 2 or cena.checksphere(de, r) or cena.linecast1(pa, de) is not None: de = pa.copy()
        alvo = p[k].copy(); cnK = Z3.copy()
        for it in range(3):
            mv = alvo - de; ln = np.linalg.norm(mv)
            if ln < 1e-5: break
            mv = mv / ln; h = cena.spherecast(de, r, mv, ln)
            if h is None: break
            enc = de + mv * max(0.0, h[2] - 0.002) + h[1] * 0.002; cnK = h[1]
            alvo = enc if it == 2 else enc + proj_plano(alvo - enc, h[1]); de = enc
        for it in range(3):
            h = cena.linecast1(pa, alvo)
            if h is None: break
            cnK = h[1]; alvo = h[0] + h[1] * min(r, 0.02) + proj_plano(alvo - h[0], h[1])
        h = cena.linecast1(pa, alvo)
        if h is not None: alvo = h[0] + h[1] * 0.005; cnK = h[1]
        if cena.checksphere(alvo, perto + r):
            melhor = np.inf; nP = Z3.copy()
            for d in DIRS + [(-cn[k] if cn[k].any() else DIRS[0])]:
                h = cena.linecast1(alvo, alvo + d * (perto + r))
                if h is not None and h[2] < melhor: melhor = h[2]; nP = h[1]
            if not cnK.any(): cnK = nP
            if melhor < r and nP.any():
                fora = alvo + nP * (r - melhor + 0.002)
                if cena.linecast1(pa, fora) is None: alvo = fora
        d0 = alvo - pa; ln = np.linalg.norm(d0); Lk = comp[k]
        if ln > 1e-5 and abs(ln - Lk) > 0.005:
            nn = cnK if cnK.any() else UP; tg = un(proj_plano(d0, nn))
            for ic, c in enumerate((pa + d0 / ln * Lk, pa + un(tg + nn * 0.15) * Lk, pa + un(tg * 0.5 + nn) * Lk, pa + nn * Lk)):
                if not cena.checksphere(c, r * 0.9) and cena.linecast1(pa, c) is None:
                    alvo = c; CONT["comp"] += 1; CONT["comp_sobe"] += ic > 0; break
        if np.linalg.norm(alvo - p[k]) > 1e-6: prev[k] = (prev[k] + (alvo - p[k])) * 0.2 + alvo * 0.8
        p[k] = alvo; ok[k] = alvo.copy(); cn[k] = cnK


def rodar(nome, so_largo=False, diag=False, dt=1 / 60.0):
    caixas, raiz, d_ini, vento, T = CENAS[nome]; cena = Cena(caixas); raiz = np.array(raiz, float); d_ini = np.array(d_ini, float)
    largo, finoR, fino, eixo, pode = medir()
    if so_largo: pode = np.zeros(NB, bool)
    n = NB; p = raiz + np.array([k * L * d_ini for k in range(n)]); prev = p.copy(); ok = p.copy(); cn = np.zeros((n, 3))
    deit = np.zeros(n, bool); lev = np.zeros(n, bool); semA = np.zeros(n); bloq = np.zeros(n); face = np.zeros(n)
    nL = np.zeros((n, 3)); nAp = np.zeros((n, 3)); comp = np.full(n, L); rU = largo.copy()
    pior = (0.0, -1, -1, -1); consultas = 0; quadros = int(T / dt); trocas = 0; hist = []; maxDeit = 0; tocouParede = 0

    def plano(j, k): return bool(nAp[j].any() and not lev[j] and face[j] == face[k] and nAp[j] @ nL[k] > MESMO_PLANO)

    def vizinhos(k): return (k == 1 or plano(k - 1, k)) and (k == n - 1 or plano(k + 1, k))

    tD = np.zeros(n); falhas = np.zeros(n); niv = np.zeros(n)

    def larga(k, motivo):
        falhas[k] = 0 if (VELHO or tD[k] >= T_FIRME) else falhas[k] + 1
        deit[k] = False; bloq[k] = min(BLOQ_MAX, BLOQUEIO * 2 ** falhas[k]); tr(k, motivo)

    ev = []; meio = None; qMeio = int(3.0 / dt) - 1 if nome == "parede" else -1

    def tr(k, motivo):
        nonlocal trocas
        trocas += 1; ev.append((q, k, motivo))

    def porque(k):      # qual vizinho falhou e por quê (só para o log)
        s = ""
        for j in ((k - 1,) if k > 1 else ()) + ((k + 1,) if k < n - 1 else ()):
            if not plano(j, k): s += "%+d:%s" % (j - k, "semPlano" if not nAp[j].any() else "lev" if lev[j] else "face" if face[j] != face[k] else "outroPlano")
        return s

    for q in range(quadros):
        # ---- Passo
        w = vento(q * dt) if vento else Z3
        p[0] = raiz; prev[0] = raiz
        for k in range(1, n):
            vel = (p[k] - prev[k]) / dt; a = (w - vel) * ARRASTO + G; prev[k] = p[k].copy(); p[k] = p[k] + vel * (dt * AMORTECE) + a * dt * dt
        for it in range(3):
            for k in range(1, n):
                dv = p[k] - p[k - 1]; ln = np.linalg.norm(dv)
                if ln < 1e-6: continue
                corr = dv * ((ln - L) / ln)
                if k == 1: p[k] -= corr
                else: p[k - 1] += corr * .5; p[k] -= corr * .5
        for k in range(1, n):
            dv = p[k] - p[k - 1]; ln = np.linalg.norm(dv); novo = p[k - 1] + dv * (L / ln) if ln > 1e-6 else p[k - 1] - UP * L
            prev[k] += (novo - p[k]) * 0.9; p[k] = novo
        # ---- Chao: raio fino só no osso deitado com os DOIS vizinhos deitados no mesmo plano (a raiz não conta)
        for k in range(1, n):
            if VELHO:
                if deit[k] and not vizinhos(k): deit[k] = False; bloq[k] = BLOQUEIO; tr(k, "vizinho " + porque(k))
                rU[k] = largo[k] if not deit[k] else (finoR[k] if k == 1 else fino[k])
            else:   # 3 degraus de raio: largo | médio (deitado, vizinho ainda não) | fino (deitado, os dois vizinhos deitados no mesmo plano)
                # o raio DESCE na hora e SOBE no máximo 2 cm por quadro (o salto de 8 para 142 mm punha o trecho vizinho a mais de 60° e
                # ele também "não cabia": dominó, um osso por quadro)
                alvoR = largo[k] if not deit[k] else (fino[k] if (k > 1 and vizinhos(k)) else finoR[k])
                cresceu = alvoR > rU[k] + 1e-6; rU[k] = min(alvoR, rU[k] + SOBE) if cresceu else alvoR
                # O Solida varre a esfera a partir de ok[k] e, se ela já começa dentro do cenário, a partir do osso anterior; com o raio
                # maior que o do osso anterior (ou que acabou de crescer) os DOIS começos ficam dentro e ele deixa o osso sem colisão
                # (45 mm na quina do degrau). Aqui: se a esfera não cabe em ok[k], procura um começo livre ali perto (normal do apoio,
                # do contato, para cima, 6 eixos; 2, 5 e 15 cm) e o Solida varre a partir dele.
                if cresceu or rU[k] > rU[k - 1] + 1e-4:
                    consultas += 1
                    if cena.checksphere(ok[k], rU[k]):
                        CONT["conserta"] = CONT.get("conserta", 0) + 1; achou = False
                        for passo_ in (0.02, 0.05, 0.15):
                            for d in [nL[k], cn[k], UP] + DIRS:
                                if not d.any(): continue
                                c = ok[k] + d * passo_; consultas += 1
                                if not cena.checksphere(c, rU[k]) and cena.linecast1(ok[k], c) is None: ok[k] = c; achou = True; break
                            if achou: break
                        if not achou: CONT["semConserto"] = CONT.get("semConserto", 0) + 1
        solida(cena, p, prev, ok, cn, rU, PERTO_APOIO, comp)
        est_a = np.zeros(n, bool); est_c = np.zeros(n, bool)
        for k in range(1, n):
            if bloq[k] > 0: bloq[k] -= dt
            if not pode[k]: continue
            dr = p[k + 1] - p[k] if k < n - 1 else p[k] - p[k - 1]
            nRef = nL[k] if nL[k].any() else cn[k]; apoio = cabe = baixo = False; nS = Z3
            if nRef.any() and dr @ dr > 1e-10:
                # o osso DEITADO procura o apoio mais longe (um trecho além do raio largo): o vizinho que sobe ao raio largo o levanta sem ele
                # perder o apoio (era o dominó "sem apoio + contato"); se o NÍVEL do apoio cai mais de 3 cm, é borda: o apoio sumiu
                longe = deit[k] and not VELHO
                consultas += 1; h = cena.linecast1(p[k], p[k] - nRef * ((largo[k] + comp[k]) if longe else (largo[k] + PERTO_APOIO + 0.01)))
                if h is not None and longe and niv[k] - h[0] @ nRef > SOME: h = None
                if h is not None: niv[k] = h[0] @ nRef
                if h is not None:
                    apoio = True; nS = h[1]; baixo = h[2] < largo[k] - 0.005; dP = proj_plano(dr, nS)
                    if dP @ dP <= 0.25 * (dr @ dr) and not VELHO:     # trecho seguinte a mais de 60° (o vizinho subiu): a caixa vai ao longo do anterior
                        da = p[k] - p[k - 1]; dP = proj_plano(da, nS); dr = da
                    if dP @ dP > 0.25 * (dr @ dr):
                        dN = un(dP); wd = np.cross(nS, dN); mg = 0.0 if (deit[k] or VELHO) else FOLGA_ENTRA; rT = max(0.002, finoR[k] - PELE); m = largo[k] - PELE + mg; a = 0.75 * L + mg; c = h[0] + nS * (rT + PELE)
                        gx, gy, gz = np.meshgrid(np.linspace(-m, m, 9), np.linspace(-rT, rT, 3), np.linspace(-a, a, 9), indexing="ij")
                        P = c + gx.reshape(-1, 1) * wd + gy.reshape(-1, 1) * nS + gz.reshape(-1, 1) * dN     # CheckBox: pontos da caixa orientada
                        consultas += 1; cabe = not bool((cena.dist(P) < 1e-9).any())
                    # assenta: o osso deitado que o Solida deixou acima do raio dele desce até o apoio (no máximo 2 cm por quadro)
                    if deit[k] and cabe and h[2] > rU[k] + 0.002:
                        ds = -nRef * min(ASSENTA, h[2] - rU[k] - 0.001); p[k] = p[k] + ds; prev[k] = prev[k] + ds; ok[k] = p[k].copy()
            est_a[k] = apoio; est_c[k] = cabe
            if apoio:
                semA[k] = 0; quer = (not cabe) and (not baixo)
                if (not quer) or (not lev[k]): nL[k] = nS.copy()
                if deit[k] and not cabe: larga(k, "naoCabe")
                elif (not deit[k]) and cabe and bloq[k] <= 0 and not lev[k] and nAp[k].any() and nAp[k] @ nS > MESMO_PLANO and (not VELHO or vizinhos(k)): deit[k] = True; tD[k] = 0; tr(k, "deita")
            else:
                semA[k] += dt; quer = (not deit[k]) or semA[k] > T_SEM_APOIO or bool(cn[k].any())
                if quer and deit[k]: larga(k, "semApoio>0,2s" if semA[k] > T_SEM_APOIO else "semApoio+contato")
            if quer and lev[k] and (VELHO or rU[k] >= largo[k] - 1e-5): nL[k] = 0     # só fica de pé com o raio largo inteiro
            lev[k] = quer
            if deit[k]: tD[k] += dt
        # ---- Aplicar
        R = np.zeros((n, 3, 3))
        for k in range(n):
            dr = p[k + 1] - p[k] if k < n - 1 else p[k] - p[k - 1]
            Rk = de_para(S, dr); nAp[k] = 0
            nS = nL[k if k > 0 else 1]
            if nS.any():
                dP = proj_plano(dr, nS)
                if dP @ dP <= (0.03 if VELHO else 0.25) * (dr @ dr) and k > 0: dP = proj_plano(p[k] - p[k - 1], nS)     # trecho quase em pé: deita ao longo do anterior
                if dP @ dP <= 1e-8: dP = proj_plano(UP if abs(nS[1]) < 0.9 else np.array([1.0, 0, 0]), nS)
                if True:
                    dN = un(dP); qP = de_para(S, dN); alvoW = np.cross(nS, dN); wP = proj_plano(qP @ eixo[k], dN)
                    if wP @ wP > 1e-6:
                        f = face[k - 1] if (k > 0 and nAp[k - 1].any()) else (-1.0 if wP @ alvoW < 0 else 1.0)
                        tg = alvoW * f; ang = np.degrees(np.arctan2(np.cross(wP, tg) @ dN, wP @ tg))
                        Rk = eixo_angulo(dN, ang) @ qP; nAp[k] = nS; face[k] = f
            R[k] = Rk
        V = VW[:, :1] * (p[VJ[:, 0]] + np.einsum("nij,nj->ni", R[VJ[:, 0]], D0)) + VW[:, 1:] * (p[VJ[:, 1]] + np.einsum("nij,nj->ni", R[VJ[:, 1]], D1))
        den = cena.dentro(V); i = int(den.argmax())
        if den[i] > pior[0]: pior = (float(den[i]), q, int(PRINC[i]), i)
        maxDeit = max(maxDeit, int(deit[1:].sum()))
        if nome == "parede": tocouParede += int(((1.0 - p[1:, 2]) < largo[1:] + 0.03).any() and (p[1:, 1] > 0.5).any())
        if LOG and q % 15 == 14: print("   q%3d %s" % (q, "".join(("D" if rU[k] < finoR[k] - 1e-6 else "d") if deit[k] else ("l" if lev[k] else "L") for k in range(1, n))))
        if q == qMeio:
            dm = cena.dist(V); fm = np.array([dm[PRINC == k].min() for k in range(1, n)]); na = (1.0 - p[1:, 2] < largo[1:] + 0.03) & (p[1:, 1] > 0.3)
            meio = (fm, deit[1:].copy(), na)
        if diag: hist.append((p.copy(), deit.copy(), rU.copy(), est_a, est_c, nL.copy(), cn.copy(), lev.copy(), nAp.copy(), V[i].copy() if den[i] > 0 else None, den.max()))
    dist = cena.dist(V); folga = np.array([dist[PRINC == k].min() for k in range(1, n)])
    print("CENA %s%s: %d quadros (%.1f s)" % (nome, " [só raio largo, nunca deita]" if so_largo else "", quadros, T))
    print("  raios (mm): largo %.0f..%.0f | fino do 1º osso (vizinho da raiz) %.0f | fino com os dois vizinhos deitados %.0f..%.0f" % (largo[1:].min() * 1e3, largo[1:].max() * 1e3, finoR[1] * 1e3, fino[2:].min() * 1e3, fino[2:].max() * 1e3))
    print("  PENETRAÇÃO da pele, pior de todos os quadros: %.2f mm%s" % (pior[0] * 1e3, "" if pior[0] <= 0 else " (quadro %d, trecho do osso %d)" % (pior[1], pior[2])))
    print("  ossos deitados (raio fino): no fim %d de %d, máximo durante a simulação %d; trocas largo<->fino no total %d" % (int(deit[1:].sum()), n - 1, maxDeit, trocas))
    if nome == "parede": print("  quadros com osso encostado na PAREDE (acima de 0,5 m do chão): %d" % tocouParede)
    print("  FOLGA por trecho no fim (mm): mín %.1f / mediana %.1f / máx %.1f; trechos a <= 8 mm: %d de %d" % (folga.min() * 1e3, np.median(folga) * 1e3, folga.max() * 1e3, int((folga <= 0.008).sum()), len(folga)))
    print("  folga por trecho (mm): " + " ".join("%.0f" % (x * 1e3) for x in folga))
    print("  estado no fim por osso (D = deitado/fino, L = largo): " + "".join("D" if d else "L" for d in deit[1:]))
    from collections import Counter
    porO = Counter(k for _, k, _ in ev); fimO = Counter(k for qq, k, _ in ev if qq >= quadros - int(2.5 / dt))
    print("  raio no fim: fino (D) %d, médio %.0f mm (d) %d, largo (L) %d: %s" % (sum(deit[k] and rU[k] < finoR[k] - 1e-6 for k in range(1, n)), finoR[2:].max() * 1e3, sum(deit[k] and rU[k] >= finoR[k] - 1e-6 for k in range(1, n)), int((~deit[1:]).sum()), "".join(("D" if rU[k] < finoR[k] - 1e-6 else "d") if deit[k] else "L" for k in range(1, n))))
    print("  trocas por osso (simulação toda): máx %d | %s" % (max(porO.values()) if porO else 0, " ".join(str(porO.get(k, 0)) for k in range(1, n))))
    print("  trocas por osso nos últimos 2,5 s: máx %d, total %d" % (max(fimO.values()) if fimO else 0, sum(fimO.values())))
    print("  motivos das trocas: " + "; ".join("%s %d" % (m.split(" ")[0], c) for m, c in Counter(m.split(" ")[0] for _, _, m in ev).most_common()))
    if meio is not None:
        fm, dm_, na = meio
        print("  COM VENTO (quadro %d, último antes do vento parar): ossos contra a parede %d; desses, deitados %d e a <= 8 mm %d; folga mediana deles %.1f mm" % (qMeio, int(na.sum()), int((dm_ & na).sum()), int((fm[na] <= 0.008).sum()), (np.median(fm[na]) * 1e3) if na.any() else -1))
        print("    folga por trecho com vento (mm): " + " ".join("%.0f" % (x * 1e3) for x in fm))
    if LOG:
        for qq, k, m in ev: print("   troca q%3d osso %2d %s" % (qq, k, m))
    print("  começo da varredura consertado (esfera não cabia em ok[k]) %d vezes; sem começo livre %d" % (CONT.get("conserta", 0), CONT.get("semConserto", 0)))
    print("  consultas novas (Raycast de apoio + CheckBox): %.1f por quadro (máx possível %d); Solida devolveu o trecho ao comprimento %d vezes, %d delas subindo o osso" % (consultas / quadros, 2 * (n - 1), CONT["comp"], CONT["comp_sobe"]))
    if diag and pior[1] >= 0:
        b = pior[2]; print("  DIAGNÓSTICO: 20 quadros antes da pior penetração (quadro %d), ossos %d..%d  [pos | D/L raio mm | apoio cabe levanta | nL | cn | nAplic]" % (pior[1], max(1, b - 1), min(n - 1, b + 1)))
        for q in range(max(0, pior[1] - 20), pior[1] + 1):
            hp, hd, hr, ha, hc, hn, hcn, hl, hna, hv, hmax = hist[q]
            print("   q%d pen %.1f mm%s" % (q, hmax * 1e3, "" if hv is None else " vértice (%.3f,%.3f,%.3f)" % tuple(hv)))
            for k in range(max(1, b - 1), min(n - 1, b + 1) + 1):
                print("      osso %d (%.3f,%.3f,%.3f) %s %.0f | %d %d %d | %s | %s | %s" % (k, hp[k][0], hp[k][1], hp[k][2], "D" if hd[k] else "L", hr[k] * 1e3, ha[k], hc[k], hl[k], np.round(hn[k], 2), np.round(hcn[k], 2), np.round(hna[k], 2)))


if __name__ == "__main__":
    a = sys.argv[1:]
    if not a or a[0] not in CENAS: print("uso: python sim_deitar.py plano|degrau|parede|vao [largo] [diag]"); sys.exit(2)
    VELHO = "velho" in a[1:]; LOG = "log" in a[1:]      # velho = regra de 24/11 15:03 (fino só com os dois vizinhos); log = estado a cada 15 quadros + cada troca
    rodar(a[0], "largo" in a[1:], "diag" in a[1:])
