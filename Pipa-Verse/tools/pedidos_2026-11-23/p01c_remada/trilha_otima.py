# P01c 24/11: fora do Blender. Critério do coordenador para a SAÍDA: arrasto de cada pé EM CONTATO (tornozelo e bola), quadro a
# quadro, ≤ aprovado + 1 mm. Procura o MENOR ajuste que cumpre isso, com dois recursos:
#   E(f)  = correção da posição do shape por quadro (x, y; zero no q0 e no q20: as emendas não mudam);
#   dL(f), dR(f) = deslocamento do tornozelo de cada pé no plano do shape, por IK (zero no q0 e no q20).
# O pé direito fica NO AR nos quadros 1..AR_D (freia levantado); o esquerdo está no ar nos quadros do passo (como na 10:19).
# uso: python trilha_otima.py AR_D medidas/v1019_xl_remar_sai.json     → trilha_otima.json
import json, sys, numpy as np
from scipy.optimize import minimize
AR_D = int(sys.argv[1]) if len(sys.argv) > 1 else 5; SEM_IK_D = int(sys.argv[4]) if len(sys.argv) > 4 else 9; PG = float(sys.argv[5]) if len(sys.argv) > 5 else 1.0; XTRA = float(sys.argv[6]) if len(sys.argv) > 6 else 0.0; SO_SHAPE = len(sys.argv) > 7 and sys.argv[7] == 'shape'; MARGEM = float(sys.argv[3]) if len(sys.argv) > 3 else 0.9
A = json.load(open('medidas/antes_xl_remar_sai.json'))
if len(sys.argv) > 2 and sys.argv[2]:
    D = json.load(open(sys.argv[2])); nz = lambda v: 99 if v is None else v
    V = {x['q']: (np.array(x['pos']['RightFoot'][:2]) * 1000, np.array(x['pos']['RightToeBase'][:2]) * 1000, nz(x['R_real_mm']), np.array(x['pos']['LeftFoot'][:2]) * 1000, np.array(x['pos']['LeftToeBase'][:2]) * 1000, nz(x['L_real_mm'])) for x in D}
else:
    exec(open('v1019_pos.py', encoding='utf-8').read()); V = {f: tuple(np.array(c, float) if isinstance(c, tuple) else c for c in v) for f, v in V1019.items()}
def da(f, o): a, b = A[f - 1]['pos'][o], A[f]['pos'][o]; return ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** .5 * 1000
C = []          # (quadro, deslocamento relativo atual, raio = aprovado + 1 − margem, osso, pé)
for f in range(1, 21):
    cR = f > AR_D + 1 and V[f][2] <= 1.0 and V[f - 1][2] <= 1.0; cL = V[f][5] <= 1.0 and V[f - 1][5] <= 1.0
    for o, i, c, pe in (('RightFoot', 0, cR, 'R'), ('RightToeBase', 1, cR, 'R'), ('LeftFoot', 3, cL, 'L'), ('LeftToeBase', 4, cL, 'L')):
        if c:
            extra = XTRA if (o == 'RightToeBase' and 12 <= f <= 16) else 0.0      # folga a mais onde o limitador do tornozelo mexe na bola do pé depois
            C.append((f, V[f][i] - V[f - 1][i], max(da(f, o) + 1.0 - MARGEM - extra, 0.3), o, pe))
# variáveis: e[1..19] (38; e[20] = −soma), dL[1..19] (38), dR[1..19] (38), sL[1..19] (19), sR[1..19] (19)
# sL, sR = giro do pé em volta do tornozelo, em mm na bola do pé (perpendicular ao eixo do pé); zero no q0 e no q20
PERP = {}
for f in range(21):
    for pe, ia, ib in (('R', 0, 1), ('L', 3, 4)):
        ax = V[f][ib] - V[f][ia]; n = np.linalg.norm(ax); PERP[(pe, f)] = (np.array([-ax[1], ax[0]]) / n, n)
def abrir(x):
    e19 = x[:38].reshape(19, 2).copy()
    if SO_SHAPE: e19[:1] = 0.0                # 2ª passada: shape parado no q1 (emenda com o laço sem tranco)
    e = np.vstack([e19, -e19.sum(axis=0)]); dL = np.vstack([[0, 0], x[38:76].reshape(19, 2), [0, 0]]); dR = np.vstack([[0, 0], x[76:114].reshape(19, 2), [0, 0]])
    if SO_SHAPE: dL = dL * 0.0; dR = dR * 0.0; x = x.copy(); x[114:] = 0.0      # 2ª passada: só a posição do shape (pés intocados)
    dL[:3] = 0.0                              # pé esquerdo sem IK nos q1–2 (as pernas estão mais perto ali: a folga perna×perna caía de 28 para 14 mm)
    dR[SEM_IK_D:] = 0.0                       # pé direito sem IK no plano do quadro SEM_IK_D em diante (o tornozelo já está no limite de 20° ali)
    sL = np.concatenate([[0], x[114:133], [0]]); sR = np.concatenate([[0], x[133:152], [0]]); return e, dL, dR, sL, sR
CF = np.array([c[0] for c in C]); CD = np.array([c[1] for c in C]); CR = np.array([c[2] for c in C]); CL = np.array([c[4] == 'L' for c in C]); CT = np.array([c[3].endswith('ToeBase') for c in C])
PL = np.array([PERP[('L', f)][0] for f in range(21)]); PR = np.array([PERP[('R', f)][0] for f in range(21)])
def viol(x):
    e, dL, dR, sL, sR = abrir(x)
    dd = np.where(CL[:, None], dL[CF] - dL[CF - 1], dR[CF] - dR[CF - 1])
    tt = np.where(CL[:, None], sL[CF, None] * PL[CF] - sL[CF - 1, None] * PL[CF - 1], sR[CF, None] * PR[CF] - sR[CF - 1, None] * PR[CF - 1])
    v = CD - e[CF - 1] + dd + np.where(CT[:, None], tt, 0.0)
    return np.linalg.norm(v, axis=1) - CR
def suave(x):
    e, dL, dR, sL, sR = abrir(x); E = np.vstack([[0, 0], np.cumsum(e, axis=0)])
    return (np.sum(dL ** 2) + np.sum(dR ** 2) + 0.5 * np.sum(np.diff(dL, 2, axis=0) ** 2) + 0.5 * np.sum(np.diff(dR, 2, axis=0) ** 2) + 1.5 * np.sum(np.diff(np.vstack([[0, 0], E, [0, 0]]), 2, axis=0) ** 2) + 0.01 * np.sum(E ** 2) + 40.0 * np.sum(E[1] ** 2) + 10.0 * np.sum((E[2] - 2 * E[1]) ** 2)      # emenda com o laço: o shape quase não se mexe nos 2 primeiros quadros
            
            + PG * 0.3 * np.sum(sL ** 2) + PG * 0.3 * np.sum(sR ** 2) + 0.5 * np.sum(np.diff(sL, 2) ** 2) + 0.5 * np.sum(np.diff(sR, 2) ** 2))
x0 = np.zeros(152); antes = float(max(viol(x0))) - MARGEM; x = x0
for peso in (1.0, 10.0, 100.0, 1e3, 1e4, 1e5, 1e6):                 # penalidade crescente
    r = minimize(lambda z: suave(z) + peso * np.sum(np.maximum(0.0, viol(z)) ** 2), x, method='L-BFGS-B', options={'maxiter': 1500, 'maxfun': 300000})
    x = r.x
e, dL, dR, sL, sR = abrir(x); v = viol(x); E = np.vstack([[0, 0], np.cumsum(e, axis=0)])
print("pé direito no ar até q", AR_D, "| pior excesso sobre (aprovado + 1 mm) antes:", round(antes, 1), "| depois:", round(float(max(v)) - MARGEM, 2), "(negativo = dentro do limite)")
print("correção do shape por quadro (mm):", [(i, round(a), round(b)) for i, (a, b) in enumerate(E)])
print("pé esquerdo por IK (mm):", [(i, round(a, 1), round(b, 1)) for i, (a, b) in enumerate(dL) if abs(a) + abs(b) > 0.05], "| maior", round(float(np.max(np.linalg.norm(dL, axis=1))), 1))
print("pé direito por IK (mm):", [(i, round(a, 1), round(b, 1)) for i, (a, b) in enumerate(dR) if abs(a) + abs(b) > 0.05], "| maior", round(float(np.max(np.linalg.norm(dR, axis=1))), 1))
print("aceleração extra (cm/q²): shape", round(float(np.max(np.linalg.norm(np.diff(E, 2, axis=0), axis=1))) / 10, 2), "| pé E", round(float(np.max(np.linalg.norm(np.diff(dL, 2, axis=0), axis=1))) / 10, 2), "| pé D", round(float(np.max(np.linalg.norm(np.diff(dR, 2, axis=0), axis=1))) / 10, 2))
gL = [float(np.degrees(sL[f] / PERP[("L", f)][1])) for f in range(21)]; gR = [float(np.degrees(sR[f] / PERP[("R", f)][1])) for f in range(21)]
print("giro do pé (°): E", [(f, round(g, 1)) for f, g in enumerate(gL) if abs(g) > 0.05], "| D", [(f, round(g, 1)) for f, g in enumerate(gR) if abs(g) > 0.05])
print("ainda fora (quadro, osso, mm acima de aprovado + 1):", [(C[i][0], C[i][3], round(float(v[i]) - MARGEM, 2)) for i in range(len(C)) if v[i] - MARGEM > 0.0])
json.dump({"AR_D": AR_D, "giroL_graus": gL, "giroR_graus": gR, "E": E.tolist(), "dL": dL.tolist(), "dR": dR.tolist(), "pior_excesso_mm": float(max(v)) - MARGEM, "ok": bool(max(v) - MARGEM <= 0.0)}, open('trilha_otima.json', 'w'))
