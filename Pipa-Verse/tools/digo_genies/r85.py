import bpy, numpy as np, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import vestir_digo as V; importlib.reload(V)
o = bpy.data.objects['Moletom_M5_Digo_M']; me = o.data; kb = me.shape_keys.key_blocks
B = np.array([v.co[:] for v in kb['Base'].data]); C = np.array([v.co[:] for v in kb['Digo'].data])
vals = np.array([x.value for x in me.attributes['peca'].data]); vv = V.vals_v(me, vals)
for t in np.unique(vv):
    m = vv == t; print('tag', t, m.sum(), 'x', np.round([B[m,0].min(), B[m,0].max()],3), 'y', np.round([B[m,1].min(), B[m,1].max()],3), 'z', np.round([B[m,2].min(), B[m,2].max()],3))
# frente do Digo: dentes/fita x tecido por faixa de altura, |x|<3cm
zv = np.where(np.isin(vv,(1,7)) & (np.abs(B[:,0])<0.03))[0]; tec = np.where(~np.isin(vv,(1,7)) & (np.abs(C[:,0])<0.03))[0]
for z in np.arange(C[zv,2].min(), C[zv,2].max()+0.01, 0.01):
    a = zv[np.abs(C[zv,2]-z)<0.005]; b = tec[np.abs(C[tec,2]-z)<0.005]
    if len(a) and len(b): print(round(z,3), 'zip y', round(C[a,1].min()*1000,1), 'tecido y', round(C[b,1].min()*1000,1), 'tags', np.unique(vv[b][np.argsort(C[b,1])[:3]]).tolist())
