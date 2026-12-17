import bpy, numpy as np
c = bpy.data.objects['Camiseta_Digo_M']; C = np.array([v.co[:] for v in c.data.shape_keys.key_blocks['Digo'].data])
zb = C[:, 2].min(); cy = float(np.median(C[C[:, 2] < zb + 0.1, 1]))
th = np.degrees(np.arctan2(C[:, 1] - cy, C[:, 0])); m = C[:, 2] < zb + 0.06
out = []
for a in range(-180, 180, 15):
    s = m & (th >= a) & (th < a + 15)
    if s.any(): out.append((a, round(float(C[s, 2].min()) * 1000, 1)))
print('altura da dobra por ângulo (graus, mm):', out)
# biquinho do meio de trás: vértices perto de x=0, y>0 na faixa
s = m & (np.abs(C[:, 0]) < 0.02) & (C[:, 1] > cy)
print('meio de trás z min', round(float(C[s, 2].min()) * 1000, 1), 'vizinhos x±4cm', round(float(C[m & (np.abs(C[:, 0] - 0.04) < 0.01) & (C[:, 1] > cy), 2].min()) * 1000, 1))
