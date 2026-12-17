# P07 / BUG-ROUPA-NPC-AXILA (25/11, ordem do coordenador): AJUSTE DE FORMA da manga, no Unity, sem Blender.
# A barriga da manga (embaixo do braço, entre o ombro e o cotovelo) sobe em direção à pele do braço até ficar a ALVO (10 mm) dela,
# com transição suave (campo de deslocamento alisado por Laplace sobre a malha, preso em zero fora da faixa): ombro, punho e gola
# não mexem. Valida fora do Unity nos mesmos quadros do tronco_roupa.py (pose T, parado, empinando, puxando):
#   manga × tronco = 0; roupa × pele = 0 (a manga que sobe não pode entrar no braço posado); razão de área dos triângulos mexidos
#   entre 0,6 e 1,6 (no repouso e posados), nenhuma face invertida (normal virada > 90°).
# Grava medidas/manga_justa_<peça>.txt (índice dx dy dz, no repouso do asset) — é o que o MangaJusta.cs aplica no Unity.
# Uso: python manga_justa.py <peça> [ALVO_mm=10] [faixa_x_ini=0.15] [faixa_x_fim=0.30]
import sys, os, numpy as np
from scipy.spatial import cKDTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tronco_roupa as tr
peca = sys.argv[1]; ALVO = float(sys.argv[2]) / 1000 if len(sys.argv) > 2 else 0.010
X0 = float(sys.argv[3]) if len(sys.argv) > 3 else 0.15; X1 = float(sys.argv[4]) if len(sys.argv) > 4 else 0.30
import glob
f = sorted(glob.glob(os.path.join(tr.MAL, f"WardrobeGear_{peca}_m_*.asset")))[0]; m = tr.Malha(f); pele = tr.pele
I4 = np.vstack([np.eye(3), np.zeros((1, 3))])
quadros = [("bind", "bind (pose T)", np.vstack([I4] * m.nb), np.vstack([I4] * pele.nb))]
for rot, est, mr, A, P, e in tr.quadros_ref:
    if mr.nome == m.nome: Am = A
    else:
        Am, ok = m.levar(mr, A)
        if ok < m.nb * 0.6: continue
    quadros.append((rot, est, Am, pele.levar(mr, A)[0]))
# ---------------------------------------------------------------- faixa: manga do braço (entre ombro e cotovelo), lado de baixo
x = np.abs(m.R[:, 0]); nR = tr.normais(m.R, m.tri)
def rampa(v, a, b): return np.clip((v - a) / (b - a), 0, 1)
fx = rampa(x, X0, X0 + 0.03) * (1 - rampa(x, X1 - 0.03, X1))          # 0 no ombro (|x| < X0) e depois do cotovelo (|x| > X1)
FN0 = float(os.environ.get('FN0', '0.0')); FN1 = float(os.environ.get('FN1', '0.5')); ITS = int(os.environ.get('ITS', '12'))
fn = rampa(-nR[:, 1], FN0, FN1)                                       # só a face de baixo da manga
alvo = np.where((m.cls == 1) & (fx > 0) & (fn > 0))[0]
Ta = pele.tri[(pele.cls[pele.tri] == 1).any(1)]
q = tr.mais_perto(pele.R, Ta, m.R[alvo]); dd = np.linalg.norm(m.R[alvo] - q, axis=1)
desl = np.zeros_like(m.R)
for n, i in enumerate(alvo):
    anda = fx[i] * fn[i] * max(0.0, dd[n] - ALVO)
    if anda > 0: desl[i] = (q[n] - m.R[i]) / dd[n] * anda
# ---------------------------------------------------------------- transição suave: Laplace no campo, só dentro da manga
viz = [[] for _ in range(m.nv)]
for a, b, c in m.tri: viz[a] += [b, c]; viz[b] += [a, c]; viz[c] += [a, b]
viz = [np.unique(v) for v in viz]
livre = (m.cls == 1) & (fx > 0)                                       # fora da faixa (ombro, punho, gola, tronco) fica 0
alvoD = desl.copy()                                                   # a subida pedida na barriga fica (o alisamento só faz a rampa em volta)
for it in range(ITS):
    novo = desl.copy()
    for i in np.where(livre)[0]:
        if len(viz[i]): novo[i] = 0.5 * desl[i] + 0.5 * desl[viz[i]].mean(0)
    desl = novo; desl[~livre] = 0
    k = np.linalg.norm(alvoD, axis=1) > np.linalg.norm(desl, axis=1); desl[k] = alvoD[k]
R2 = m.R + desl
# a manga que sobe passa a seguir o braço: recebe os pesos da pele do braço mais perto (pelo bindpose), na proporção da subida
D2 = m.D.copy()
if os.environ.get("PESOS", "1") == "1":
    idxS = {k: i for i, k in enumerate(m.chave)}; mapa = np.array([idxS.get(k, -1) for k in pele.chave])
    vA = np.unique(Ta); kdS = cKDTree(pele.R[vA])
    for i in np.where(np.linalg.norm(desl, axis=1) > 1e-4)[0]:
        j = vA[kdS.query(R2[i])[1]]; row = np.zeros(m.nb); okp = True
        for b in np.where(pele.D[j] > 0)[0]:
            if mapa[b] < 0: okp = False; break
            row[mapa[b]] += pele.D[j, b]
        if not okp: continue
        f_ = min(1.0, np.linalg.norm(desl[i]) / 0.02); D2[i] = (1 - f_) * m.D[i] + f_ * row
        top = np.argsort(D2[i])[::-1][:4]; nova = np.zeros(m.nb); nova[top] = D2[i][top]; D2[i] = nova / nova.sum()
mex = np.where(np.linalg.norm(desl, axis=1) > 1e-5)[0]
tmx = m.tri[np.isin(m.tri, mex).any(1)]
def areas(Q, T): return 0.5 * np.linalg.norm(np.cross(Q[T[:, 1]] - Q[T[:, 0]], Q[T[:, 2]] - Q[T[:, 0]]), axis=1)
def nfaces(Q, T): n = np.cross(Q[T[:, 1]] - Q[T[:, 0]], Q[T[:, 2]] - Q[T[:, 0]]); return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
print(f"## {peca} ({m.nome}): ALVO {ALVO*1000:.0f} mm da pele do braço, faixa |x| {X0:.2f}–{X1:.2f} m; {len(alvo)} vértices na barriga da manga, "
      f"{len(mex)} mexem (com a transição); maior subida {np.linalg.norm(desl, axis=1).max()*1000:.1f} mm")
print("| estado | quadro | manga dentro do tronco ANTES | DEPOIS (v, prof.) | manga dentro da PELE antes → depois | área dos tri mexidos (mín–máx) | faces viradas |")
print("|---|---|---|---|---|---|---|")
ok = True
for rot, est, A, Ap in quadros:
    Q0 = m.posar(A); Q1 = m.posar(A, R2, D2)
    d0, p0 = tr.dentro(m, Q0); d1, p1 = tr.dentro(m, Q1)
    S = pele.posar(Ap); cand = np.where(m.cls == 1)[0]
    w0 = tr.voltas(S, pele.tri, Q0[mex]); w1 = tr.voltas(S, pele.tri, Q1[mex])
    a0, a1 = areas(Q0, tmx), areas(Q1, tmx); r = a1 / np.maximum(a0, 1e-12)
    vir = int((np.einsum("ij,ij->i", nfaces(Q0, tmx), nfaces(Q1, tmx)) < 0).sum())
    pd0, pd1 = int((np.abs(w0) > 0.5).sum()), int((np.abs(w1) > 0.5).sum())
    bom = len(d1) == 0 and pd1 <= pd0 and pd1 == 0 and r.min() >= 0.6 and r.max() <= 1.6 and vir == 0
    ok &= bom
    print(f"| {est} | {rot} | {len(d0)} v, {p0*1000:.1f} mm | {len(d1)} v, {p1*1000:.1f} mm | {pd0} → {pd1} | {r.min():.2f}–{r.max():.2f} | {vir} | {'ok' if bom else 'FALHA'}")
print("RESULTADO:", "PASSA" if ok else "NÃO PASSA")
with open(os.path.join(tr.MED, f"manga_justa_{peca}.txt"), "w") as fo:
    fo.write(f"# {m.nome} nv={m.nv} ALVO={ALVO} faixa={X0}-{X1} resultado={'PASSA' if ok else 'NAO_PASSA'}\n")
    for i in mex: fo.write(f"{i} {desl[i,0]:.6f} {desl[i,1]:.6f} {desl[i,2]:.6f}\n")
if os.environ.get("DIAG"):
    dmap = {i: dd[n] for n, i in enumerate(alvo)}; kdA = cKDTree(pele.R[np.unique(Ta)])
    for rot, est, A, Ap in quadros[1:]:
        d1, _ = tr.dentro(m, m.posar(A, R2, D2))
        for i in d1: print(f"DIAG {rot} v{i}: |x| {x[i]:.3f} y {m.R[i,1]:.3f} ny {nR[i,1]:+.2f} fx {fx[i]:.2f} fn {fn[i]:.2f} pele_braço {kdA.query(m.R[i])[0]*1000:.0f} mm subiu {np.linalg.norm(desl[i])*1000:.1f} mm")
