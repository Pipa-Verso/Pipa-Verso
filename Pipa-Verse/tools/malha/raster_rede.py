# Raster da rede viária nova (07/10/2026) para o recorte das superfícies antigas no Unity: grade de 0,5 m com o TIPO
# (0 nada, 1 pista/asfalto, 2 calçada/canteiro/ilha) e a ALTURA da superfície nova em cada célula.
# Saída: tools/malha/unity/rede_raster.bin (cabeçalho x0 z0 passo nx nz + byte tipo[nz*nx] + float32 altura[nz*nx]).
import json, os, struct, numpy as np
from PIL import Image, ImageDraw
PASTA = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(PASTA, "unity")
J = json.load(open(os.path.join(PASTA, "malha.json")))
X0, Z0, PASSO = -280.0, -200.0, 0.5; NX, NZ = int(1360 / PASSO), int(840 / PASSO)
tipo = np.zeros((NZ, NX), np.uint8); alt = np.full((NZ, NX), np.nan, np.float32)
def pinta(nome, t):
    m = J[nome]; V = np.array(m["v"]); T = np.array(m["t"])
    if not len(T): return
    P = V[T]; nrm = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); topo = np.abs(nrm[:, 2]) > 0.5 * (np.linalg.norm(nrm, axis=1) + 1e-12)
    P = P[topo]; ids = Image.new("I", (NX, NZ), 0); d = ImageDraw.Draw(ids)
    for i, tri in enumerate(P):
        d.polygon([((x - X0) / PASSO, (y - Z0) / PASSO) for x, y, z in tri], fill=i + 1)
    a = np.array(ids, np.int64); sel = a > 0
    zc = P[:, :, 2].mean(axis=1)
    novo = sel & ((tipo == 0) | (t == 1))
    tipo[novo] = t; alt[novo] = zc[a[novo] - 1]
    print(nome, int(sel.sum()), "células")
for n in ("Calcadas", "Canteiros_centrais", "Ilhas_rotatorias", "Pracas_novas", "Lotes_predios_removidos"): pinta(n, 2)
for n in [k for k in J if k.startswith("Asfalto")]: pinta(n, 1)
with open(os.path.join(OUT, "rede_raster.bin"), "wb") as f:
    f.write(struct.pack("<fffii", X0, Z0, PASSO, NX, NZ)); f.write(tipo.tobytes()); f.write(np.nan_to_num(alt, nan=-999.0).astype(np.float32).tobytes())
print("raster", NX, "x", NZ, "| asfalto %.0f m², calçada %.0f m²" % ((tipo == 1).sum() * PASSO ** 2, (tipo == 2).sum() * PASSO ** 2))
