# 17/10/2026 lojas_casas: perfil do piso em frente à fachada, pelos triângulos lidos do Unity (ruas_tri.bin)
import numpy as np, ler, sys
a = ler.ruas(); V = a['v'].astype(np.float64); C = a['c']; Y = a['y']
NOME = {1: 'asfalto', 2: 'calcada', 3: 'canteiro', 4: 'lote/chao', 5: 'Vila_Rua'}
def amostra(x, z):
    ax, az, bx, bz, cx, cz = V.T
    d = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz)
    with np.errstate(divide='ignore', invalid='ignore'):
        l1 = ((bz - cz) * (x - cx) + (cx - bx) * (z - cz)) / d; l2 = ((cz - az) * (x - cx) + (ax - cx) * (z - cz)) / d
    l3 = 1 - l1 - l2; m = (l1 >= -1e-4) & (l2 >= -1e-4) & (l3 >= -1e-4) & (d != 0)
    if not m.any(): return ('-', None)
    i = np.where(m)[0]; j = i[np.argmax(Y[i])]; return (NOME[int(C[j])], float(Y[j]))
def perfil(x, z, nx, nz, ate=16):
    out = []; ult = None; ini = 0
    for d in np.arange(-1.0, ate + 0.001, 0.25):
        k = amostra(x + nx * d, z + nz * d); k = (k[0], None if k[1] is None else round(k[1], 2))
        if k != ult:
            if ult is not None: out.append((ini, d - 0.25, ult))
            ult = k; ini = d
    out.append((ini, ate, ult)); return out
if __name__ == '__main__':
    C_ = [("Vila G130", 60.75, 55.1, 0, 1), ("Vila G123", 72.6, 54.5, 0, 1), ("Vila G126", -59.3, 55.2, 0, 1), ("Vila G133", -75.3, 54.8, 0, 1), ("Vila G121 ref", 25, 56.5, 0, 1),
          ("LN 0653", -91.45, 271.04, 0, -1), ("LN 0655", -73.5, 270.95, 0, -1), ("LN 0579a", 48, 271.0, 0, -1), ("LN 0579b", 60, 271.0, 0, -1), ("LN 0602", -18.67, 254.54, 0, 1),
          ("C Q3_043", 356.88, 248.4, 1, 0), ("C Q15_044a", 356.88, 344, 1, 0), ("C Q15_044b", 356.88, 356, 1, 0), ("C Q21_046", 356.88, 463.2, 1, 0), ("C Q21_048", 356.88, 508.4, 1, 0),
          ("C Q16_090 O", 381.08, 378.5, -1, 0), ("C Q22_073 O", 383.46, 466, -1, 0), ("C Q4_036 O", 382.39, 228, -1, 0), ("C Q9_014 O", 384.15, 309.4, -1, 0)]
    for n, x, z, nx, nz in C_:
        print('##', n, (x, z), (nx, nz))
        for i0, i1, k in perfil(x, z, nx, nz): print('   %5.2f..%5.2f m  %s y=%s' % (i0, i1, k[0], k[1]))
