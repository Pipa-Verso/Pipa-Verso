# P07: marca num .obj (malha assada no 1º quadro da puxada) os vértices que a medida achou "dentro" (linhas DIAG do resumo) e
# desenha de frente e de lado, com os de dentro em vermelho. Uso: python marcar_vertices.py <resumo> <obj> <png>
import sys, re, numpy as np, matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
resumo, obj, png = sys.argv[1:4]
txt = open(resumo, encoding="utf-8").read(); malha = re.search(r"_(WardrobeGear_[A-Za-z0-9]+_0)_quadro", obj).group(1)
idx = sorted({int(m) for l in txt.splitlines() if "DIAG " + malha in l for m in re.findall(r"v(\d+):", l)})
V = np.array([[float(x) for x in l.split()[1:4]] for l in open(obj) if l.startswith("v ")])
c = V.mean(0); V = V - c
fig, ax = plt.subplots(1, 2, figsize=(10, 6))
for a, (i, j, nome) in zip(ax, [(0, 1, "frente (x, y)"), (2, 1, "lado (z, y)")]):
    a.scatter(V[:, i], V[:, j], s=1, c="#9a9a9a")
    if idx: a.scatter(V[idx, i], V[idx, j], s=30, c="red", edgecolors="k", linewidths=0.5)
    a.set_title(f"{malha} — {nome}"); a.set_aspect("equal"); a.axis("off")
fig.suptitle(f"vértices 'dentro' (vermelho): {idx}", fontsize=9); fig.tight_layout(); fig.savefig(png, dpi=130)
print(malha, len(V), "vértices; marcados", idx)
