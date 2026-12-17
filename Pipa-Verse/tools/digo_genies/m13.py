import bpy, bmesh, numpy as np, sys; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import cabeca_meshy as CM
mo = bpy.data.objects['Molde_Digo']; from mathutils import Matrix; mo.matrix_world = Matrix()
cor = CM.cor_vertices(mo.data)
P = np.zeros(len(mo.data.vertices) * 3); mo.data.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
r, g, b = cor[:, 0], cor[:, 1], cor[:, 2]
verm = (g < r * 0.30) & (b < r * 0.40) & (r > 0.3)
for z0, z1 in ((1.16, 1.19), (1.19, 1.21), (1.21, 1.24), (1.24, 1.30)):
    m = verm & (P[:, 2] >= z0) & (P[:, 2] < z1)
    q = P[m]
    print(f'z {z0}-{z1}: vermelhos {m.sum()}', (q.min(0).round(3), q.max(0).round(3)) if len(q) else '')
# pele: anel em cada altura (só pele)
pele = (g > r * 0.42) & (r > 0.3)
for z in (1.18, 1.19, 1.20, 1.21, 1.22):
    s = P[pele & (np.abs(P[:, 2] - z) < 0.002) & (np.abs(P[:, 0]) < 0.12)]
    ang = np.degrees(np.arctan2(s[:, 0], -(s[:, 1] - 0.0)))
    cob = len(np.unique(np.round(ang / 10)))
    print(f'pele z{z}: {len(s)} pts, cobertura angular {cob}/36, x {s[:,0].min():.3f}..{s[:,0].max():.3f} y {s[:,1].min():.3f}..{s[:,1].max():.3f}')
