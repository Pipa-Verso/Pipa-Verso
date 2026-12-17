import bpy, numpy as np
P = np.array([v.co for v in bpy.data.objects['D_olhoE'].data.shape_keys.key_blocks[0].data])
print('min', P.min(0).round(4), 'max', P.max(0).round(4), 'tam mm', ((P.max(0)-P.min(0))*1000).round(1))
c = P.mean(0); d = np.linalg.norm(P-c,axis=1); print('dist ao centro mm pct', np.percentile(d,[0,10,50,90,100]).round(4)*1000)
# perfil em y
for y in np.linspace(P[:,1].min(), P[:,1].max(), 8):
    m = np.abs(P[:,1]-y) < 0.0015
    if m.sum(): print(round(y,4), m.sum(), 'raio xz mm', (np.sqrt(((P[m][:, [0,2]]-c[[0,2]])**2).sum(1)).max()*1000).round(1))
G = np.array([v.co for v in bpy.data.objects['G_olhoE'].data.vertices]); print('G tam mm', ((G.max(0)-G.min(0))*1000).round(1))
