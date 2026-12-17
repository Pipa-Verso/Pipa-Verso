# Floresta (Cenario/ReeloCity/Floresta/arvores.bytes, FlorestaReelo.cs) depois da malha viária nova (07/10/2026): tira as
# árvores que ficariam DENTRO dos bairros na posição nova, sobre a rede nova (asfalto/calçada/canteiro, +2 m) e sobre as
# quadras/praças novas. Backup do arquivo original ao lado (arvores_antes_malha_0710.bytes).
raise SystemExit("OBSOLETO (07/10/2026): a floresta é gerada por tools/ue/rs/floresta_tropical.cs (já só fora da cidade). Este script lia o backup
"
                 "de antes da malha (lista de modelos antiga) e quebrava o arvores.bytes — não rodar.")
import json, os, struct, shutil, numpy as np
from PIL import Image, ImageDraw
PASTA = os.path.dirname(os.path.abspath(__file__))
ARQ = os.path.join(PASTA, "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenario", "ReeloCity", "Floresta", "arvores.bytes")
BK = ARQ.replace("arvores.bytes", "arvores_antes_malha_0710.bytes")
if not os.path.exists(BK): shutil.copy(ARQ, BK)
J = json.load(open(os.path.join(PASTA, "malha.json")))
with open(os.path.join(PASTA, "unity", "rede_raster.bin"), "rb") as f:
    X0, Z0, PASSO, NX, NZ = struct.unpack("<fffii", f.read(20)); tipo = np.frombuffer(f.read(NX * NZ), np.uint8).reshape(NZ, NX).copy()
# quadras/praças novas também ocupam
img = Image.fromarray(np.zeros((NZ, NX), np.uint8)); d = ImageDraw.Draw(img)
for nome in ("Quadras_novas_lotes", "Pracas_novas"):
    V = np.array(J[nome]["v"]); T = np.array(J[nome]["t"])
    for tri in V[T] if len(T) else []: d.polygon([((x - X0) / PASSO, (y - Z0) / PASSO) for x, y, z in tri], fill=1)
ocup = (tipo > 0) | (np.array(img) > 0)
from scipy import ndimage
ocup = ndimage.binary_dilation(ocup, iterations=int(2.0 / PASSO))
BN = J["_bairros_novos"]
b = open(BK, "rb").read(); p = 0; saida = bytearray(); tirou = {"bairro": 0, "rede": 0}; total = 0
while p < len(b):
    n, = struct.unpack_from("<i", b, p); p += 4; M = np.frombuffer(b, np.float32, n * 16, p).reshape(n, 16); p += n * 64
    x, z = M[:, 3], M[:, 11]                                           # m[0,3], m[2,3] (linha-major)
    dentro = np.zeros(n, bool)
    for r in BN.values(): dentro |= (x >= r[0] - 2) & (x <= r[1] + 2) & (z >= r[2] - 2) & (z <= r[3] + 2)
    i = ((x - X0) / PASSO).astype(int); j = ((z - Z0) / PASSO).astype(int); ok = (i >= 0) & (j >= 0) & (i < NX) & (j < NZ)
    na_rede = np.zeros(n, bool); na_rede[ok] = ocup[j[ok], i[ok]]
    fica = ~dentro & ~na_rede; tirou["bairro"] += int(dentro.sum()); tirou["rede"] += int((na_rede & ~dentro).sum()); total += n
    saida += struct.pack("<i", int(fica.sum())) + M[fica].astype(np.float32).tobytes()
open(ARQ, "wb").write(bytes(saida))
print("árvores:", total, "| tiradas dentro dos bairros:", tirou["bairro"], "| sobre a rede/quadras novas:", tirou["rede"], "| ficam:", total - sum(tirou.values()))
