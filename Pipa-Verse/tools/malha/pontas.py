# Pontas soltas das ruas de cada bairro (07/10/2026, Eduardo: "fazer todas as ligações de rua que estão sem... conectar todas
# as ruas perfeitamente, sem espaçamentos de sobra"). Do asfalto real da cena (tools/trafego/asfalto.bin, grade de 1 m):
# esqueleto do asfalto de cada bairro -> pontas (grau 1) = rua que termina; para cada uma: posição exata da BORDA do asfalto
# (onde a ligação tem de começar), direção da rua, largura e altura. Saída: tools/malha/pontas.json (posições de HOJE e NOVAS).
import json, math, os
import numpy as np
from scipy import ndimage
from skimage.morphology import skeletonize
PASTA = os.path.dirname(os.path.abspath(__file__))
T = os.path.join(PASTA, "..", "trafego")
G = json.load(open(os.path.join(PASTA, "hoje_asfalto.json"))); NX, NZ, X0, Z0 = G["nx"], G["nz"], G["x0"], G["z0"]
RAW = np.fromfile(os.path.join(PASTA, "hoje_asfalto.bin"), dtype=np.uint8, count=NX * NZ).reshape(NZ, NX).astype(bool)
ALT = np.fromfile(os.path.join(PASTA, "hoje_asfalto.bin"), dtype=np.float32, offset=NX * NZ).reshape(NZ, NX)
R = json.load(open(os.path.join(PASTA, "rede.json"), encoding="utf-8"))
VIZ8 = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)]
saida = {}
for nome, h in R["bairros_hoje"].items():
    nv = R["bairros_novos"][nome]; dx, dz = nv[0] - h[0], nv[2] - h[2]
    i0, i1, j0, j1 = int(h[0] - X0), int(h[1] - X0), int(h[2] - Z0), int(h[3] - Z0)    # corta na borda: ligação antiga não conta
    m = RAW[j0:j1, i0:i1].copy()
    m = ndimage.binary_closing(m, iterations=1)
    lab, n = ndimage.label(m); tam = ndimage.sum(m, lab, range(1, n + 1))
    m = np.isin(lab, [k + 1 for k, t in enumerate(tam) if t >= 120])
    dt = ndimage.distance_transform_edt(m)
    sk = skeletonize(m); viz = ndimage.convolve(sk.astype(np.uint8), np.ones((3, 3), np.uint8), mode="constant") - sk
    pontas = []
    for (j, i) in zip(*np.nonzero(sk & (viz == 1))):
        # anda pelo esqueleto ~12 m para achar a direção e se não é um toco de esquina
        cam = [(j, i)]; vis = {(j, i)}
        while len(cam) < 14:
            y, x = cam[-1]; prox = None
            for a, b in VIZ8:
                q = (y + a, x + b)
                if 0 <= q[0] < sk.shape[0] and 0 <= q[1] < sk.shape[1] and sk[q] and q not in vis: prox = q; break
            if prox is None: break
            cam.append(prox); vis.add(prox)
            if viz[prox] >= 3: break
        larg = 2 * float(np.median([dt[c] for c in cam]))
        wx0, wz0 = X0 + i0 + cam[0][1], Z0 + j0 + cam[0][0]
        na_borda = min(wx0 - h[0], h[1] - wx0, wz0 - h[2], h[3] - wz0) < 6.0      # toco de saída encostado na borda do bairro
        if (len(cam) < 10 and not (na_borda and len(cam) >= 3)) or larg < 5.5: continue   # toco de esquina / beco estreito
        (yA, xA), (yB, xB) = cam[0], cam[-1]
        ux, uz = (xA - xB), (yA - yB); L = math.hypot(ux, uz) or 1; ux, uz = ux / L, uz / L   # sentido de saída da rua
        # avança da ponta do esqueleto até a borda do asfalto
        px, pz = xA + 0.5, yA + 0.5
        for _ in range(40):
            qx, qz = px + ux * 0.5, pz + uz * 0.5
            if not (0 <= int(qz) < m.shape[0] and 0 <= int(qx) < m.shape[1]) or not m[int(qz), int(qx)]: break
            px, pz = qx, qz
        wx, wz = X0 + i0 + px, Z0 + j0 + pz
        y = float(ALT[int(wz - Z0), int(wx - X0)]) if RAW[int(wz - Z0), int(wx - X0)] else float(ALT[yA + j0, xA + i0])
        pontas.append({"hoje": [round(wx, 2), round(wz, 2)], "novo": [round(wx + dx, 2), round(wz + dz, 2)], "dir": [round(ux, 3), round(uz, 3)],
                       "larg": round(larg, 1), "y": round(y, 2)})
    saida[nome] = pontas
    print(nome, len(pontas), "pontas:", [(p["novo"], p["dir"], p["larg"], p["y"]) for p in pontas])
json.dump(saida, open(os.path.join(PASTA, "pontas.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
