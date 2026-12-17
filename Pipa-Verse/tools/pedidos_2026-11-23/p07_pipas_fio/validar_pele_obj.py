# P07 (25/11): pele do braço × tronco no quadro gravado da puxada (PUX*_PELE_*_quadro.obj), FORA do Unity.
# Reaproveita a leitura do validar_axila_obj.py (asset YAML + ajuste afim por osso). Mede quais vértices do braço estão dentro
# do tronco (número de voltas, sem a costura + 1 aresta) e simula abrir o braço (abdução no ombro, ponderada pelo peso da cadeia
# do braço) de 0 a 20° para achar quanto falta para 0 dentro.  Uso: python validar_pele_obj.py <asset> <obj>
import sys, numpy as np
sys.argv = [sys.argv[0], sys.argv[1], sys.argv[2], "0.10", "0.9"]
exec(open(__file__.replace("validar_pele_obj.py", "validar_axila_obj.py"), encoding="utf-8").read().split("# 3) a regra")[0])
Q0 = P
r = dentro(Q0)
print(f"obj gravado: {len(r)} vértices do braço dentro do tronco, prof máx {max([x for _, x in r], default=0)*1000:.1f} mm: {[i for i, _ in r]}")
for i, d in r:
    top = np.argsort(D0[i])[::-1][:4]
    print(f"  v{i}: prof {d*1000:.1f} mm | ossos (x do osso em repouso, peso) " + ", ".join(f"b{b}(x={posOsso[b,0]:+.2f}) {D0[i,b]:.2f}" for b in top if D0[i,b] > 0))
if not r: sys.exit()
lado = np.sign(posOsso[np.argmax(D0[r[0][0]]), 0])
cadeia = np.where(lado * posOsso[:, 0] > 0.12)[0]          # ombro/braço/antebraço/mão do lado do vértice que entrou
ombro = cadeia[np.argmin(np.abs(posOsso[cadeia, 0]))]       # o osso da cadeia mais perto do centro (clavícula/ombro)
braco = [b for b in cadeia if b != ombro]
braco0 = min(braco, key=lambda b: abs(posOsso[b, 0]))       # articulação do ombro (cabeça do úmero)
def ponto(b, p):  # posição posada de um ponto de repouso preso ao osso b (afim ajustado)
    return np.hstack([p, 1.0]) @ A[b * 4:(b + 1) * 4]
piv = ponto(braco0, posOsso[braco0])
outro = np.where(-lado * posOsso[:, 0] > 0.12)[0]; outro0 = min(outro, key=lambda b: abs(posOsso[b, 0])) if len(outro) else None
dirLado = piv - ponto(outro0, posOsso[outro0]) if outro0 is not None else np.array([lado, 0, 0.]); dirLado[1] = 0; dirLado /= np.linalg.norm(dirLado)
frente = np.cross(dirLado, [0, 1, 0]); frente /= np.linalg.norm(frente)
wb = D0[:, braco].sum(1)
print(f"pivô do ombro (posado) {np.round(piv, 3)}; cadeia do braço {len(braco)} ossos; eixo de abdução {np.round(frente, 2)}")
def girar(Q, graus):
    Rm = []; out = Q.copy()
    for s in (1, -1):
        a = np.radians(graus) * s; k = frente; c, sn = np.cos(a), np.sin(a)
        Kx = np.array([[0, -k[2], k[1]], [k[2], 0, -k[0]], [-k[1], k[0], 0]]); Rm.append(np.eye(3) * c + sn * Kx + (1 - c) * np.outer(k, k))
    # escolhe o sentido que AFASTA a mão do tronco
    mao = Q[np.argmax(wb * (lado * (Q[:, 0] - piv[0]) * 0 + np.linalg.norm(Q - piv, axis=1)))]
    best = max(Rm, key=lambda R: np.dot((mao - piv) @ R.T, dirLado))
    v = Q - piv; rot = v @ best.T
    return piv + v + wb[:, None] * (rot - v)
for g in (0, 2, 4, 6, 8, 10, 12, 15, 20):
    rr = dentro(girar(Q0, g)); print(f"  braço +{g:2d}° de abdução: {len(rr)} dentro, prof máx {max([x for _, x in rr], default=0)*1000:5.1f} mm")
print(f"ajuste afim: erro mediano {np.median(erro)*1000:.1f} mm, p95 {np.percentile(erro, 95)*1000:.1f} mm")
