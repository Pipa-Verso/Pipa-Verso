# P01c 24/11: PROVA numérica (fora do Blender) do menor total possível de arrasto da bola do pé ESQUERDO na entrada.
# Fixos: a posição da bola em relação ao shape no q0 (= pose do andar) e no q14 (= pose do laço): é o que "salto de emenda 0,0 mm"
# exige. Livres: a posição da bola em TODOS os quadros do meio (q1…q13), sem nenhuma outra restrição (qualquer trilha de shape,
# qualquer IK, qualquer giro). Minimiza a soma dos deslocamentos por quadro. Depois tenta a mesma coisa com o total preso a 68,5.
import json, numpy as np
from scipy.optimize import minimize
D = json.load(open('medidas/depois_xl_remar_entra.json')); A = json.load(open('medidas/antes_xl_remar_entra.json')); N = len(D)
b0 = np.array(D[0]['pos']['LeftToeBase'][:2]) * 1000; b1 = np.array(D[N - 1]['pos']['LeftToeBase'][:2]) * 1000
ap = sum(float(np.linalg.norm(np.array(A[f]['pos']['LeftToeBase'][:2]) - np.array(A[f - 1]['pos']['LeftToeBase'][:2]))) * 1000 for f in range(1, N))
print("bola do pé E em relação ao shape (mm): q0", np.round(b0, 1), "| q%d" % (N - 1), np.round(b1, 1), "| distância em linha reta", round(float(np.linalg.norm(b1 - b0)), 2))
print("tênis E × shape por quadro (mm):", [D[f]['L_real_mm'] for f in range(N)], "| tênis D × shape:", [D[f]['R_real_mm'] for f in range(N)])
def total(x):
    p = np.vstack([b0, x.reshape(N - 2, 2), b1]); return float(np.sum(np.sqrt(np.sum(np.diff(p, axis=0) ** 2, axis=1) + 1e-12)))
x0 = np.array([np.array(D[f]['pos']['LeftToeBase'][:2]) * 1000 for f in range(1, N - 1)]).ravel()
r = minimize(total, x0, method='L-BFGS-B', options={'maxiter': 20000, 'maxfun': 2000000, 'ftol': 1e-14, 'gtol': 1e-10})
print("total atual da v2: %.2f mm | total do aprovado: %.2f | limite pedido (aprovado + 3): %.2f" % (total(x0), ap, ap + 3))
print("MENOR total possível com os dois extremos fixos (otimizador, %d variáveis livres): %.2f mm" % (2 * (N - 2), r.fun))
r2 = minimize(lambda z: 0.0, x0, method='SLSQP', constraints=[{'type': 'ineq', 'fun': lambda z: (ap + 3.0) - total(z)}], options={'maxiter': 2000})
print("com o total preso a ≤ %.2f mm: o resolvedor %s; melhor total que ele alcançou: %.2f mm (falta %.2f)" % (ap + 3, "ACHOU solução" if total(r2.x) <= ap + 3 + 1e-6 else "NÃO achou solução", total(r2.x), total(r2.x) - (ap + 3)))
