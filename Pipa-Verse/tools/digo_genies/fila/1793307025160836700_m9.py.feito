import bpy, numpy as np
def k(n): return np.array([v.co[:] for v in bpy.data.objects[n].data.shape_keys.key_blocks['Digo'].data])
G = k('Digo_genies_3_pele'); E = np.vstack([k('Digo_genies_4_olhoD'), k('Digo_genies_5_olhoE')])
print('genies olhos centro', E.mean(0).round(4), 'frente y', E[:,1].min().round(4), 'larg cada', np.ptp(k('Digo_genies_5_olhoE')[:,0]).round(4), 'sep', (k('Digo_genies_5_olhoE').mean(0)-k('Digo_genies_4_olhoD').mean(0)).round(4))
f = G[G[:, 1] < -0.03]; print('genies queixo', f[:, 2].min().round(4), 'topo', G[:, 2].max().round(4))
n = G[np.abs(G[:, 0]) < 0.02]; i = n[:, 1].argmin(); print('genies ponta nariz', n[i].round(4))
print('genies orelha x max', G[:, 0].max().round(4), 'nuca y max', G[:, 1].max().round(4))
