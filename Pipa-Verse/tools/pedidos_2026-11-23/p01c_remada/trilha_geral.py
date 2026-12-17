# P01c 24/11: versão geral do trilha_otima.py para laço, entrada e saída (fora do Blender).
# Critério: em cada quadro em que o tênis da v2 está em contato (≤ 1 mm neste quadro e no anterior), tornozelo e bola do pé andam
# em relação ao shape no máximo o que andam no aprovado + 1 mm. Recursos (o menor ajuste que cumpre):
#   E(f) posição do shape; dL/dR(f) tornozelo no plano por IK; sL/sR(f) giro do pé (mm na bola). Tudo zero nos quadros ZERO
#   (emendas: pose e shape têm de ficar exatamente como estão) — por padrão o primeiro e o último.
# uso: python trilha_geral.py NOME modo(shape|tudo) margem "zeros,separados,por,vírgula" [quadros sem IK do pé direito a partir de]
#   lê medidas/antes_NOME.json e medidas/depois_NOME.json; grava trilha_NOME.json
import json, sys, numpy as np
from scipy.optimize import minimize
NOME = sys.argv[1]; MODO = sys.argv[2]; MARGEM = float(sys.argv[3]); A = json.load(open(f'medidas/antes_{NOME}.json')); D = json.load(open(sys.argv[6] if len(sys.argv) > 6 and sys.argv[6] else f'medidas/depois_{NOME}.json'))
N = min(len(A), len(D)); ZERO = sorted(set([0, N - 1] + [int(x) for x in sys.argv[4].split(',') if x])) if len(sys.argv) > 4 else [0, N - 1]
nz = lambda v: 99 if v is None else v
V = {f: (np.array(D[f]['pos']['RightFoot'][:2]) * 1000, np.array(D[f]['pos']['RightToeBase'][:2]) * 1000, nz(D[f]['R_real_mm']), np.array(D[f]['pos']['LeftFoot'][:2]) * 1000, np.array(D[f]['pos']['LeftToeBase'][:2]) * 1000, nz(D[f]['L_real_mm'])) for f in range(N)}
def da(f, o): a, b = A[f - 1]['pos'][o], A[f]['pos'][o]; return ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** .5 * 1000
C = []
for f in range(1, N):
    cR = V[f][2] <= 1.0 and V[f - 1][2] <= 1.0; cL = V[f][5] <= 1.0 and V[f - 1][5] <= 1.0
    for o, i, c, pe in (('RightFoot', 0, cR, 'R'), ('RightToeBase', 1, cR, 'R'), ('LeftFoot', 3, cL, 'L'), ('LeftToeBase', 4, cL, 'L')):
        if c: C.append((f, V[f][i] - V[f - 1][i], max(da(f, o) + 1.0 - MARGEM, 0.2), o, pe))
CF = np.array([c[0] for c in C]); CD = np.array([c[1] for c in C]); CR = np.array([c[2] for c in C]); CL = np.array([c[4] == 'L' for c in C]); CT = np.array([c[3].endswith('ToeBase') for c in C])
PERP = {}
for f in range(N):
    for pe, ia, ib in (('R', 0, 1), ('L', 3, 4)):
        ax = V[f][ib] - V[f][ia]; n = np.linalg.norm(ax); PERP[(pe, f)] = (np.array([-ax[1], ax[0]]) / n, n)
PL = np.array([PERP[('L', f)][0] for f in range(N)]); PR = np.array([PERP[('R', f)][0] for f in range(N)])
MASK = np.ones(N); MASK[ZERO] = 0.0; n2 = 2 * N
def abrir(x):
    E = x[:n2].reshape(N, 2) * MASK[:, None]
    if MODO == 'shape': z = np.zeros((N, 2)); return E, z, z, np.zeros(N), np.zeros(N)
    dL = x[n2:2 * n2].reshape(N, 2) * MASK[:, None]; dR = x[2 * n2:3 * n2].reshape(N, 2) * MASK[:, None]
    sL = x[3 * n2:3 * n2 + N] * MASK; sR = x[3 * n2 + N:3 * n2 + 2 * N] * MASK; return E, dL, dR, sL, sR
def viol(x):
    E, dL, dR, sL, sR = abrir(x)
    dd = np.where(CL[:, None], dL[CF] - dL[CF - 1], dR[CF] - dR[CF - 1])
    tt = np.where(CL[:, None], sL[CF, None] * PL[CF] - sL[CF - 1, None] * PL[CF - 1], sR[CF, None] * PR[CF] - sR[CF - 1, None] * PR[CF - 1])
    v = CD - (E[CF] - E[CF - 1]) + dd + np.where(CT[:, None], tt, 0.0)
    return np.linalg.norm(v, axis=1) - CR
def suave(x):
    E, dL, dR, sL, sR = abrir(x)
    return (np.sum(dL ** 2) + np.sum(dR ** 2) + 0.5 * np.sum(np.diff(dL, 2, axis=0) ** 2) + 0.5 * np.sum(np.diff(dR, 2, axis=0) ** 2) + 1.5 * np.sum(np.diff(E, 2, axis=0) ** 2) + 0.01 * np.sum(E ** 2)
            + 0.3 * np.sum(sL ** 2) + 0.3 * np.sum(sR ** 2) + 0.5 * np.sum(np.diff(sL, 2) ** 2) + 0.5 * np.sum(np.diff(sR, 2) ** 2))
OSSOS = ('RightFoot', 'RightToeBase', 'LeftFoot', 'LeftToeBase'); CO = np.array([OSSOS.index(c[3]) for c in C]) if C else np.zeros(0, int)
TOT_AP = np.array([sum(da(f, o) for f in range(1, N)) for o in OSSOS])          # total do aprovado por osso (todos os quadros)
def totais(x):
    E, dL, dR, sL, sR = abrir(x)
    dd = np.where(CL[:, None], dL[CF] - dL[CF - 1], dR[CF] - dR[CF - 1])
    tt = np.where(CL[:, None], sL[CF, None] * PL[CF] - sL[CF - 1, None] * PL[CF - 1], sR[CF, None] * PR[CF] - sR[CF - 1, None] * PR[CF - 1])
    nrm = np.sqrt(np.sum((CD - (E[CF] - E[CF - 1]) + dd + np.where(CT[:, None], tt, 0.0)) ** 2, axis=1) + 1e-6)
    return np.array([nrm[CO == k].sum() for k in range(4)])
def pen_total(x): return np.sum(np.maximum(0.0, totais(x) - (TOT_AP + 3.0 - 2.0)) ** 2)      # total ≤ aprovado + 3 mm (mira em +1)
nv = n2 if MODO == 'shape' else 3 * n2 + 2 * N
x = np.zeros(nv); antes = float(max(viol(x))) - MARGEM if len(C) else 0.0
for peso in (1.0, 10.0, 100.0, 1e3, 1e4, 1e5, 1e6):
    x = minimize(lambda z: suave(z) + peso * np.sum(np.maximum(0.0, viol(z)) ** 2) + peso * pen_total(z), x, method='L-BFGS-B', options={'maxiter': 1500, 'maxfun': 300000}).x
E, dL, dR, sL, sR = abrir(x); v = viol(x)
gL = [float(np.degrees(sL[f] / PERP[('L', f)][1])) for f in range(N)]; gR = [float(np.degrees(sR[f] / PERP[('R', f)][1])) for f in range(N)]
print(NOME, MODO, "| zeros", ZERO, "| pior excesso sobre (aprovado + 1 mm) antes:", round(antes, 2), "| depois:", round(float(max(v)) - MARGEM, 2))
print("  shape: maior correção", round(float(np.max(np.linalg.norm(E, axis=1))), 1), "mm | IK pé E", round(float(np.max(np.linalg.norm(dL, axis=1))), 1), "| IK pé D", round(float(np.max(np.linalg.norm(dR, axis=1))), 1), "| giro E", round(max(abs(g) for g in gL), 1), "° | giro D", round(max(abs(g) for g in gR), 1), "°")
print("  totais em contato v2 / aprovado (mm):", {o: (round(float(a_), 1), round(float(b_), 1)) for o, a_, b_ in zip(OSSOS, totais(x), TOT_AP)})
print("  ainda fora (quadro, osso, mm):", [(int(C[i][0]), C[i][3], round(float(v[i]) - MARGEM, 2)) for i in range(len(C)) if v[i] - MARGEM > 0.0][:14])
json.dump({"NOME": NOME, "AR_D": 0, "E": E.tolist(), "dL": dL.tolist(), "dR": dR.tolist(), "giroL_graus": gL, "giroR_graus": gR, "pior_excesso_mm": float(max(v)) - MARGEM}, open(f'trilha_{NOME}.json', 'w'))
