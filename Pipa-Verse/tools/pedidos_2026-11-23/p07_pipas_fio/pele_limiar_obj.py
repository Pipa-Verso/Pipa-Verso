# P07 (25/11): quanto o braço precisa abrir (abdução no ombro) para a pele do braço sair do tronco no quadro gravado.
# Gira os vértices pelo peso da cadeia do braço (ossos do lado do vértice com |x| > 0,11 m: úmero/twists/antebraço/mão; a clavícula fica de fora)
# em volta da cabeça do úmero (posição posada do osso, pelo ajuste afim) e mede as voltas GLOBAIS contra o tronco inteiro (asset).
# Uso: python pele_limiar_obj.py <asset da pele> <obj>
import sys, numpy as np
sys.argv = sys.argv[:3] + ["0.1", "0.9"]
exec(open(__file__.replace("pele_limiar_obj.py", "validar_axila_obj.py"), encoding="utf-8").read().split("# 3) a regra")[0])
T = tri[(cls[tri] == 2).all(1)]
def voltas(Q, idx):
    out = []
    for i in idx:
        q = Q[i]; a, b, cc = Q[T[:, 0]] - q, Q[T[:, 1]] - q, Q[T[:, 2]] - q; la, lb, lc = [np.linalg.norm(x, axis=1) for x in (a, b, cc)]
        num = np.einsum("ij,ij->i", a, np.cross(b, cc)); den = la * lb * lc + np.einsum("ij,ij->i", a, b) * lc + np.einsum("ij,ij->i", a, cc) * lb + np.einsum("ij,ij->i", b, cc) * la
        out.append((2 * np.arctan2(num, den)).sum() / (4 * np.pi))
    return np.array(out)
lado = np.sign(posOsso[np.argmax(D0[1719]), 0])
braco = np.where(lado * posOsso[:, 0] > 0.11)[0]          # da cabeça do úmero (|x| 0,128) para fora; a clavícula fica em |x| < 0,11
umero = braco[np.argmin(np.abs(posOsso[braco, 0]))]
def ponto(b, p): return np.hstack([p, 1.0]) @ A[b * 4:(b + 1) * 4]
piv = ponto(umero, posOsso[umero]); wb = D0[:, braco].sum(1)
outros = np.where(-lado * posOsso[:, 0] > 0.11)[0]; o0 = outros[np.argmin(np.abs(posOsso[outros, 0]))]
lat = piv - ponto(o0, posOsso[o0]); lat[1] = 0; lat /= np.linalg.norm(lat); eixo = np.cross(lat, [0, 1., 0]); eixo /= np.linalg.norm(eixo)
# costura braço×tronco + 1 aresta fora (a mesma exclusão do p07_medir.cs): braço = peso da cadeia > 0,5
bra = wb > 0.5; ct = tri[(bra[tri].any(1)) & ((cls[tri] == 2).any(1))].ravel(); cost = np.zeros(nv, bool); cost[ct] = True
vizB = cost.copy(); vizB[tri[cost[tri].any(1)].ravel()] = True
cand = np.where(bra & ~vizB & (np.min(np.linalg.norm(P[:, None, :] - P[cls == 2][None, ::7, :], axis=2), 1) < 0.05))[0]
print(f"úmero b{umero} pivô {np.round(piv,3)}; {len(cand)} vértices do braço a < 5 cm do tronco testados; ajuste afim erro mediano {np.median(erro)*1000:.1f} mm")
def rot(g):
    a = np.radians(g); K = np.array([[0, -eixo[2], eixo[1]], [eixo[2], 0, -eixo[0]], [-eixo[1], eixo[0], 0]])
    return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K
cot = P[np.argmax(wb * np.linalg.norm(P - piv, axis=1))] - piv
sinal = 1 if np.dot(cot @ rot(10).T, lat) > np.dot(cot, lat) else -1
# abdução do ombro no quadro (geometria, como o p07_medir/Biomecanica): úmero (cabeça → osso mais longe da cadeia até |x| 0,31)
# no referencial do tronco: "fora" = do ombro do outro lado para este, "cima" = y do mundo
cot_b = braco[np.argmin(np.abs(np.abs(posOsso[braco, 0]) - 0.307))]
cotovelo = ponto(cot_b, posOsso[cot_b]); sup = cotovelo - piv; sup /= np.linalg.norm(sup)
abd = np.degrees(np.arcsin(np.clip(np.dot(sup, lat), -1, 1)))
grade = [x * 0.5 for x in range(-30, 41)]   # −15…+20°
cont = {}
for g in grade:
    v = P - piv; Q = piv + v + wb[:, None] * (v @ rot(sinal * g).T - v)
    cont[g] = int((np.abs(voltas(Q, cand)) > 0.5).sum())
lim = None
for g in sorted(grade, reverse=True):
    if cont[g] > 0: lim = g + 0.5; break
if lim is None: lim = grade[0]
print(f"RESULTADO abd_no_quadro={abd:.1f} dentro_agora={cont[0.0]} limiar_extra={lim:+.1f} abd_de_contato={abd + lim:.1f}")
