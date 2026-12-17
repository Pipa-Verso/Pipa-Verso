# Protótipo EXATO do empurrão da CapaBarbeiroGravada (20/10/2026): cápsulas cônicas por setor (coxa, canela, pé, braço,
# antebraço, mão, pescoço), raio = maior distância ao eixo dos vértices da malha vestida (osso dominante), medido a cada quadro.
import numpy as np
CADEIAS = [("LeftUpLeg","LeftLeg"),("LeftLeg","LeftFoot"),("LeftFoot","LeftToeBase"),
           ("RightUpLeg","RightLeg"),("RightLeg","RightFoot"),("RightFoot","RightToeBase"),
           ("LeftArm","LeftForeArm"),("LeftForeArm","LeftHand"),("LeftHand","LeftHandMiddle3"),
           ("RightArm","RightForeArm"),("RightForeArm","RightHand"),("RightHand","RightHandMiddle3"),
           ("Neck","Head")]
NS, NA = 16, 24
# pontas: o eixo do pé vai além do ToeBase (bico da bota) e o da mão além do Middle3 (ponta dos dedos)
ALONGA = {2: 0.8, 5: 0.8, 8: 0.35, 11: 0.35}
RMAX_PESCOCO = 0.07
def cadeia_do_osso(nome):
    """Índice da cápsula do osso dominante (pelo nome; *Twist*/*Bind* vão para o osso de origem). -1 = nenhuma."""
    for pre, k in (("LeftUpLeg",0),("LeftLeg",1),("LeftFoot",2),("LeftToe",2),("RightUpLeg",3),("RightLeg",4),("RightFoot",5),("RightToe",5),
                   ("LeftForeArm",7),("LeftArm",6),("LeftHand",8),("RightForeArm",10),("RightArm",9),("RightHand",11),("Neck",12)):
        if nome.startswith(pre): return k
    return -1
def base(a):
    a = a / np.linalg.norm(a); ref = np.array([0,1.,0]) if abs(a[1]) < 0.9 else np.array([1.,0,0])
    e1 = np.cross(a, ref); e1 /= np.linalg.norm(e1); return e1, np.cross(a, e1)
def local(R, o, P): return (np.asarray(P) - o) @ R          # = inverse(R) * (p - o)
def coords(q, ax):
    L2 = ax @ ax; t = q @ ax / L2; tc = np.clip(t, 0, 1)
    r = q - tc[:,None] * ax[None]; d = np.linalg.norm(r, axis=1)
    e1, e2 = base(ax); ang = np.arctan2(r @ e2, r @ e1)
    return tc, r, d, ang
def raios(seg, pts, cad):
    """seg: lista (R(3x3), origem, eixo_local). pts (n,3) vértices vestidos; cad (n,) cápsula de cada um."""
    RAD = np.zeros((len(seg), NS, NA)); ok = np.zeros(len(seg), bool)
    for k, (R, o, ax) in enumerate(seg):
        q = local(R, o, pts[cad == k])
        if len(q) == 0: continue
        tc, r, d, ang = coords(q, ax)
        if k == len(seg) - 1 and len(seg) == len(CADEIAS):     # pescoço: só a pele do pescoço (trapézio/ombros ficam fora)
            m = d < RMAX_PESCOCO; tc, d, ang = tc[m], d[m], ang[m]
        si = np.minimum((tc * NS).astype(int), NS - 1); ai = ((ang + np.pi) / (2*np.pi) * NA).astype(int) % NA
        cel = np.zeros((NS, NA)); np.maximum.at(cel, (si, ai), d)
        for s in range(NS):                                   # célula vazia: maior raio da fatia (ou da vizinha)
            if cel[s].max() > 0: cel[s][cel[s] == 0] = cel[s].max()
        for s in list(range(NS)) + list(range(NS-1, -1, -1)):
            if cel[s].max() == 0:
                viz = [cel[x].max() for x in (s-1, s+1) if 0 <= x < NS]
                cel[s][:] = max(viz) if viz else 0
        RAD[k] = cel; ok[k] = cel.max() > 0
    return RAD, ok
def empurrar(seg, RAD, ok, P, folga, voltas=2, eixo=None):
    """eixo: (ponto, direção) do eixo do corpo (pescoço, vertical): o pano sempre sai para o lado de FORA (longe do eixo),
    nunca para trás da perna/braço (rasgaria o pano em volta do membro)."""
    P = P.copy()
    for _ in range(voltas):
        for k, (R, o, ax) in enumerate(seg):
            if not ok[k]: continue
            q = local(R, o, P); t = q @ ax / (ax @ ax)
            perto = (t > -0.5) & (t < 1.5)
            if not perto.any(): continue
            tc, r, d, ang = coords(q[perto], ax)
            # interpolação bilinear entre centros de célula
            sf = np.clip(tc * NS - 0.5, 0, NS - 1); s0 = np.floor(sf).astype(int); s1 = np.minimum(s0 + 1, NS - 1); ws = sf - s0
            af = (ang + np.pi) / (2*np.pi) * NA - 0.5; a0 = np.floor(af).astype(int); wa = af - a0; a0 %= NA; a1 = (a0 + 1) % NA
            Rr = (RAD[k][s0,a0]*(1-wa)+RAD[k][s0,a1]*wa)*(1-ws) + (RAD[k][s1,a0]*(1-wa)+RAD[k][s1,a1]*wa)*ws
            Rr = Rr + (folga[k] if hasattr(folga, '__len__') else folga)
            dentro = d < Rr
            if not dentro.any(): continue
            ids = np.where(perto)[0][dentro]
            rr_ = r[dentro]
            if eixo is not None:
                pe, de = eixo; w = P[ids] - pe; w = w - np.outer(w @ de, de)          # fora = horizontal, a partir do eixo
                w /= np.maximum(np.linalg.norm(w, axis=1), 1e-6)[:, None]; wl = w @ R
                wl = wl - np.outer(wl @ ax, ax) / (ax @ ax)                          # no plano da seção do membro
                dt_ = np.sum(rr_ * wl, axis=1); trs = dt_ < 0
                rr_[trs] = rr_[trs] - 2 * dt_[trs][:, None] * wl[trs] / np.maximum(np.sum(wl[trs] ** 2, axis=1), 1e-9)[:, None]
            dirl = rr_ / np.maximum(np.linalg.norm(rr_, axis=1), 1e-6)[:,None]
            nq = (tc[dentro][:,None] * ax[None]) + dirl * Rr[dentro][:,None]
            P[ids] = o + nq @ R.T
    return P


def vizinhos(T, n):
    """Arestas únicas (a,b) da malha triangulada."""
    E = np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); E = np.unique(np.sort(E, axis=1), axis=0)
    return E


def empurrar_liso(seg, RAD, ok, P, folga, E, voltas=6, aneis=3, lam=0.5, fixos=None, eixo=None):
    """Empurra e alisa só a região mexida (+ 'aneis' vizinhos), alternando, para o pano contornar sem pontas nem rasgos."""
    n = len(P); P0 = P
    Q = empurrar(seg, RAD, ok, P, folga, eixo=eixo)
    mex = np.linalg.norm(Q - P, axis=1) > 5e-4
    reg = mex.copy()
    for _ in range(aneis):
        r2 = reg.copy(); r2[E[:, 0]] |= reg[E[:, 1]]; r2[E[:, 1]] |= reg[E[:, 0]]; reg = r2
    if fixos is not None: reg &= ~fixos
    deg = np.zeros(n); np.add.at(deg, E[:, 0], 1); np.add.at(deg, E[:, 1], 1)
    for _ in range(voltas):
        D = Q - P0                                            # alisa o DESLOCAMENTO (a forma do pano gravado continua)
        S = np.zeros_like(D); np.add.at(S, E[:, 0], D[E[:, 1]]); np.add.at(S, E[:, 1], D[E[:, 0]])
        M = S / np.maximum(deg, 1)[:, None]
        D[reg] = D[reg] * (1 - lam) + M[reg] * lam
        Q = empurrar(seg, RAD, ok, P0 + D, folga, eixo=eixo)
    return Q
