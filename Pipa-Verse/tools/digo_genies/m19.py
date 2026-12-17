import bpy, numpy as np, sys, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import cabeca_meshy as CM
from mathutils import Matrix
mo = bpy.data.objects['Molde_Digo']; mo.matrix_world = Matrix()
cor = CM.cor_vertices(mo.data); P = np.zeros(len(mo.data.vertices) * 3); mo.data.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
pele = (cor[:, 1] > cor[:, 0] * 0.42) & (cor[:, 0] > 0.3)
cam = (cor[:, 1] < cor[:, 0] * 0.30) & (cor[:, 0] > 0.3)
# para cada ângulo em volta do pescoço: altura da gola (camiseta mais alta perto do pescoço) e do queixo (pele mais baixa da cabeça)
cx, cy = 0.0, 0.01
n = P[(np.hypot(P[:, 0] - cx, P[:, 1] - cy) < 0.11) & (P[:, 2] > 1.12) & (P[:, 2] < 1.30)]
cn = cor[(np.hypot(P[:, 0] - cx, P[:, 1] - cy) < 0.11) & (P[:, 2] > 1.12) & (P[:, 2] < 1.30)]
camn = (cn[:, 1] < cn[:, 0] * 0.30) & (cn[:, 0] > 0.3)
ang = np.degrees(np.arctan2(n[:, 0] - cx, -(n[:, 1] - cy)))
for a in range(-180, 180, 30):
    m = np.abs(((ang - a + 180) % 360) - 180) < 15
    gola = n[m & camn][:, 2].max() if (m & camn).any() else None
    print(f'ângulo {a:4d} (0=frente): gola até z {gola if gola is None else round(float(gola), 3)}')
