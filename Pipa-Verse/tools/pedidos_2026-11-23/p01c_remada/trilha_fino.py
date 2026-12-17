# P01c 24/11: acerto fino SÓ da posição do shape (fora do Blender) para uma ação já ajustada: mantém o arrasto por quadro
# ≤ aprovado + 1 mm (com margem) e leva a aceleração de cada osso a ≤ max(pico do aprovado, 5,4 cm/q²). Zero nas emendas.
# uso: python trilha_fino.py NOME margem_mm margem_acel_cm   → trilha_NOME.json (mesmo formato; dL, dR e giros zerados)
import json, sys, numpy as np
from scipy.optimize import minimize
NOME = sys.argv[1]; MARGEM = float(sys.argv[2]); MAC = float(sys.argv[3]); A = json.load(open(f'medidas/antes_{NOME}.json')); D = json.load(open(f'medidas/depois_{NOME}.json')); N = min(len(A), len(D))
ZERO = sorted(set([0, N - 1] + [int(x) for x in sys.argv[4].split(',') if x])) if len(sys.argv) > 4 else [0, N - 1]
nz = lambda v: 99 if v is None else v
def P(M, f, o): return np.array(M[f]['pos'][o]) * 1000
def da(f, o): return float(np.linalg.norm((P(A, f, o) - P(A, f - 1, o))[:2]))
C = []
for f in range(1, N):
    for l, os_ in (('L', ('LeftFoot', 'LeftToeBase')), ('R', ('RightFoot', 'RightToeBase'))):
        if nz(D[f][l + '_real_mm']) <= 1.0 and nz(D[f - 1][l + '_real_mm']) <= 1.0:
            for o in os_: C.append((f, (P(D, f, o) - P(D, f - 1, o))[:2], max(da(f, o) + 1.0 - MARGEM, 0.2), o))
CF = np.array([c[0] for c in C]); CD = np.array([c[1] for c in C]); CR = np.array([c[2] for c in C])
OS = ('RightFoot', 'RightToeBase', 'LeftFoot', 'LeftLeg', 'RightLeg', 'LeftHand', 'RightHand'); AC = []; LIM = []
for o in OS:
    pa = np.array([P(A, f, o) for f in range(N)]); pv = np.array([P(D, f, o) for f in range(N)])
    lim = max(float(np.max(np.linalg.norm(np.diff(pa, 2, axis=0), axis=1))) / 10.0, 5.4)
    AC.append(np.diff(pv, 2, axis=0)); LIM.append(lim * 10.0 - MAC * 10.0)
AC = np.array(AC); LIM = np.array(LIM); MASK = np.ones(N); MASK[ZERO] = 0.0
def E_(x): return x.reshape(N, 2) * MASK[:, None]
# emenda entrada → laço (só quando NOME é a entrada): aceleração q12 da entrada → q0 do laço → q1 do laço, por osso, ≤ pico do
# osso dentro dos dois clipes (emendas_medidas.json) menos MAC. É a mesma conta do emendas_medir.py (a entrada repete o último quadro).
EM = None
if NOME == 'xl_remar_entra':
    DL = json.load(open('medidas/depois_xl_remar.json')); JE = json.load(open('emendas_medidas.json'))['_v2']['entrada→laço']['acel_cm_q2']
    EB = list(JE.keys()); EM = np.array([P(DL, 1, o) - 2 * P(DL, 0, o) + P(D, N - 3, o) for o in EB]); ELIM = np.array([JE[o][1] * 10.0 - MAC * 10.0 for o in EB])
def vem(x):
    if EM is None: return np.zeros(1) - 1.0
    E = E_(x); a = EM.copy(); a[:, 0] -= E[N - 3, 0]; a[:, 1] -= E[N - 3, 1]; return np.linalg.norm(a, axis=1) - ELIM

def viol(x):
    E = E_(x); return np.linalg.norm(CD - (E[CF] - E[CF - 1]), axis=1) - CR
def vac(x):
    E = E_(x); e2 = np.diff(E, 2, axis=0); a = AC.copy(); a[:, :, 0] -= e2[:, 0]; a[:, :, 1] -= e2[:, 1]; return np.linalg.norm(a, axis=2) - LIM[:, None]
x = np.zeros(2 * N); print(NOME, "antes: pior arrasto sobre (aprovado+1)", round(float(max(viol(x))) - MARGEM, 2), "| pior aceleração sobre o limite (cm/q²)", round(float(np.max(vac(x))) / 10 - MAC, 2))
for peso in (1.0, 10.0, 100.0, 1e3, 1e4, 1e5, 1e6):
    x = minimize(lambda z: np.sum(E_(z) ** 2) + 2.0 * np.sum(np.diff(E_(z), 2, axis=0) ** 2) + peso * (np.sum(np.maximum(0, viol(z)) ** 2) + np.sum(np.maximum(0, vac(z)) ** 2) + np.sum(np.maximum(0, vem(z)) ** 2)), x, method='L-BFGS-B', options={'maxiter': 3000, 'maxfun': 300000}).x
E = E_(x); print(NOME, "depois: pior arrasto sobre (aprovado+1)", round(float(max(viol(x))) - MARGEM, 2), "| pior aceleração sobre o limite", round(float(np.max(vac(x))) / 10 - MAC, 2), "| maior correção do shape (mm)", round(float(np.max(np.linalg.norm(E, axis=1))), 2))
if EM is not None: print("   emenda entrada→laço, aceleração por osso (cm/q²) antes → depois / limite:", {o: (round(float(np.linalg.norm(EM[i])) / 10, 2), round(float(vem(x)[i] + ELIM[i]) / 10, 2), round(float(ELIM[i]) / 10 + MAC, 2)) for i, o in enumerate(EB)})
z = np.zeros((N, 2)).tolist(); json.dump({"NOME": NOME, "AR_D": 0, "E": E.tolist(), "dL": z, "dR": z, "giroL_graus": [0.0] * N, "giroR_graus": [0.0] * N}, open(f'trilha_{NOME}.json', 'w'))
