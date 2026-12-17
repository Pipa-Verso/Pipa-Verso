# L02: conta os postes de luz "ornamentais" da Laje Nova, que estão FUNDIDOS numa malha só (Postes_ornamentais_P05I.asset):
# lê as posições dos vértices (stride 48: pos 3f, normal 3f, tangente 4f, uv 2f) e agrupa as colunas por x/z.
import re, struct, json, numpy as np
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree
F = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/P05/Postes_ornamentais_P05I.asset"
t = open(F, encoding="utf-8").read()
n = int(re.search(r"m_VertexCount: (\d+)", t).group(1)); hx = re.search(r"_typelessdata: ([0-9a-f]+)", t).group(1)
b = bytes.fromhex(hx); st = len(b) // n
V = np.array([struct.unpack_from("<3f", b, i * st) for i in range(n)])
# a malha está no espaço local do objeto (raiz em x -10, y 0,25, z 323, sem rotação: conferido em cena02.pkl)
W = V + np.array([-10.0, 0.25, 323.0])
xz = W[:, [0, 2]]; kd = cKDTree(xz); pares = kd.query_pairs(0.6, output_type="ndarray")
from scipy.sparse import coo_matrix
m = coo_matrix((np.ones(len(pares)), (pares[:, 0], pares[:, 1])), shape=(n, n))
k, lab = connected_components(m, directed=False)
col = []
for c in range(k):
    s = W[lab == c]
    if np.ptp(s[:, 1]) > 2.5: col.append((round(float(s[:, 0].mean()), 1), round(float(s[:, 2].mean()), 1), round(float(s[:, 1].min()), 1), round(float(s[:, 1].max()), 1)))
print("stride", st, "vértices", n, "grupos", k, "colunas (altura > 2,5 m):", len(col))
json.dump(col, open("ornamentais.json", "w"), indent=0)
P = json.load(open("postes.json", encoding="utf-8")); E = [p for p in P if p["classe"] != "luz"]
ke = cKDTree([[p["x"], p["z"]] for p in E])
perto = []
for x, z, y0, y1 in col:
    d, j = ke.query([x, z])
    if d < 5: perto.append((x, z, E[j]["nome"], round(float(d), 1)))
print("ornamentais a < 5 m de poste de energia:", len(perto)); [print("  ", p) for p in perto]
