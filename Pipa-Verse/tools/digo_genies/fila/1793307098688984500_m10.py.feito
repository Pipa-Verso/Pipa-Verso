import bpy, numpy as np
mo = bpy.data.objects['Molde_Digo']; me = mo.data
P = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3)
M = np.array(mo.matrix_world); P = (np.c_[P, np.ones(len(P))] @ M.T)[:, :3]
pele = np.load('molde_pele_mask.npy')
G = np.array([v.co[:] for v in bpy.data.objects['Digo_genies_3_pele'].data.shape_keys.key_blocks['Digo'].data])
def larg(Q, z, yfr=-0.0):
    s = Q[(np.abs(Q[:, 2] - z) < 0.004) & (Q[:, 1] < yfr)]
    return np.ptp(s[:, 0]) * 100 if len(s) > 3 else 0
def frente(Q, z):
    s = Q[(np.abs(Q[:, 2] - z) < 0.003) & (np.abs(Q[:, 0]) < 0.01)]
    return s[:, 1].min() * 100 if len(s) else 0
R = P[pele & (P[:, 2] > 1.17)]
print(' z     | larg rosto (frente) ref  gen | perfil y ref  gen | larg total ref gen')
for z in np.arange(1.20, 1.52, 0.02):
    print(f"{z:.2f} | {larg(R, z, -0.02):5.1f} {larg(G, z, -0.02):5.1f} | {frente(R, z):6.1f} {frente(G, z):6.1f} | {larg(R, z, 1):5.1f} {larg(G, z, 1):5.1f}")
# boca da referência: vértices rosados/avermelhados na frente
