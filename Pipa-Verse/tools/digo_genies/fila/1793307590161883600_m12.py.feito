import bpy, numpy as np
from mathutils import Matrix
mo = bpy.data.objects['Molde_Digo']; mo.matrix_world = Matrix()
P = np.zeros(len(mo.data.vertices) * 3); mo.data.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
pele = np.load('molde_pele_mask.npy')
G = np.array([v.co[:] for v in bpy.data.objects['Digo_genies_6_pele'].data.shape_keys.key_blocks['Digo'].data])
H3 = np.array([v.co[:] for v in bpy.data.objects['Digo_genies_3_pele'].data.shape_keys.key_blocks['Digo'].data])
def anel(Q, z, lim=0.12):
    s = Q[(np.abs(Q[:, 2] - z) < 0.004) & (np.abs(Q[:, 0]) < lim) & (np.abs(Q[:, 1]) < lim)]
    if len(s) < 5: return None
    c = np.array([(s[:,0].max()+s[:,0].min())/2, (s[:,1].max()+s[:,1].min())/2]); return c.round(3), np.ptp(s[:,0]).round(3), np.ptp(s[:,1]).round(3), len(s)
for z in np.arange(1.10, 1.26, 0.02):
    print(f'z{z:.2f} meshy pele {anel(P[pele], z)} | genies corpo {anel(G, z)} | genies cabeça {anel(H3, z)}')
print('meshy vértices acima de 1.15:', int((P[:,2] > 1.15).sum()))
