# P07 (25/11): o "pele dentro" do p07_medir.cs é real? Compara, no .obj da pele gravado no quadro, o número de voltas LOCAL
# (como o p07_medir.cs: só triângulos do tronco nas células 3×3×3 de 15 cm em volta do ponto) com o GLOBAL (todo o tronco),
# e conta as bordas abertas do tronco (a pele "_recorte" tem buracos onde a roupa cobre: voltas numa superfície aberta mentem).
# Uso: python pele_voltas_obj.py <asset da pele> <obj> v1 v2 ...
import sys, numpy as np
vs = [int(x) for x in sys.argv[3:]]; sys.argv = sys.argv[:3] + ["0.1", "0.9"]
exec(open(__file__.replace("pele_voltas_obj.py", "validar_axila_obj.py"), encoding="utf-8").read().split("# 3) a regra")[0])
F = np.array([[int(x.split("/")[0]) - 1 for x in l.split()[1:4]] for l in open(obj) if l.startswith("f ")])
print(f"triângulos: asset {len(tri)}, obj (recorte) {len(F)}")
def tronco(i): return cls[i] == 2
for nome, TT in (("asset inteiro", tri), ("recorte (obj)", F)):
    T = TT[(cls[TT] == 2).all(1)]
    ed = np.sort(np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1); u, c = np.unique(ed, axis=0, return_counts=True)
    print(f"== {nome}: tronco {len(T)} triângulos, {int((c == 1).sum())} arestas de borda aberta")
    cen = (P[T[:, 0]] + P[T[:, 1]] + P[T[:, 2]]) / 3; cel = np.floor(cen / 0.15).astype(int)
    for i in vs:
        q = P[i]
        def wn(S):
            a, b, cc = P[S[:, 0]] - q, P[S[:, 1]] - q, P[S[:, 2]] - q; la, lb, lc = [np.linalg.norm(x, axis=1) for x in (a, b, cc)]
            num = np.einsum("ij,ij->i", a, np.cross(b, cc)); den = la * lb * lc + np.einsum("ij,ij->i", a, b) * lc + np.einsum("ij,ij->i", a, cc) * lb + np.einsum("ij,ij->i", b, cc) * la
            return (2 * np.arctan2(num, den)).sum() / (4 * np.pi)
        k = np.floor(q / 0.15).astype(int); loc = T[(np.abs(cel - k) <= 1).all(1)]
        dmin = np.min(np.linalg.norm(P[cls == 2] - q, axis=1))
        top = np.argsort(D0[i])[::-1][:3]
        print(f"   v{i}: classe {cls[i]} costura+1={viz[i]} | voltas LOCAL {wn(loc):+.2f} ({len(loc)} tri) | voltas GLOBAL {wn(T):+.2f} | vértice de tronco mais perto {dmin*1000:.1f} mm | pesos {[(int(b), round(float(D0[i,b]),2)) for b in top]}")
