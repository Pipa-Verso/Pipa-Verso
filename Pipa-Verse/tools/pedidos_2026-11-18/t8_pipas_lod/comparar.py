# T8: folhas de comparação lado a lado (LOD0 forçado = como era perto x depois), recorte no centro (a pipa) ampliado
import cv2, numpy as np, sys
E = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/"
for N in sys.argv[1:]:
    linhas = []
    for d in (6, 12, 20, 40, 80, 120):
        a = cv2.imread(f"{E}t8_{N}_{d}m_lod0.png"); b = cv2.imread(f"{E}t8_{N}_{d}m_depois.png")
        if a is None or b is None: continue
        h, w = a.shape[:2]; r = int(min(h * 0.48, max(40, h * 0.48 * 12 / d)))
        cy, cx = h // 2, w // 2
        def rec(i):
            c = i[cy - r:cy + r, cx - r:cx + r]; return cv2.resize(c, (360, 360), interpolation=cv2.INTER_NEAREST if r < 180 else cv2.INTER_AREA)
        dif = cv2.absdiff(a, b)[cy - r:cy + r, cx - r:cx + r]; dm = float(dif.mean())
        par = np.hstack([rec(a), rec(b)])
        cv2.putText(par, f"{d} m  esq: LOD0 (antes)  dir: depois   dif media {dm:.1f}", (6, 22), cv2.FONT_HERSHEY_SIMPLEX, 0.55, (255, 255, 255), 2)
        linhas.append(par)
    if linhas: cv2.imwrite(f"{E}t8_{N}_comparacao_lado_a_lado.png", np.vstack(linhas)); print(N, len(linhas))
    ims = [cv2.imread(f"{E}t8_{N}_6m_{k}.png") for k in ("lod0", "forcaLOD1", "forcaLOD2")]
    if all(i is not None for i in ims):
        h, w = ims[0].shape[:2]; r = int(h * 0.45)
        cv2.imwrite(f"{E}t8_{N}_6m_LOD0_LOD1_LOD2_zoom.png", np.hstack([cv2.resize(i[h//2-r:h//2+r, w//2-r:w//2+r], (480, 480)) for i in ims]))
