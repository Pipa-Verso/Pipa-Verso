import bpy, numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
z = np.load(D+"ajuste_fino.npz"); X=z['X']; X0=z['Xini']
lab = z['labios']; den = z['dentro']
print('labios y', X[lab][:,1].min().round(4), X[lab][:,1].max().round(4), 'z', X[lab][:,2].min().round(4), X[lab][:,2].max().round(4))
print('dentro y', X[den][:,1].min().round(4), X[den][:,1].max().round(4), 'z', X[den][:,2].min().round(4), X[den][:,2].max().round(4))
print('dentro ini y', X0[den][:,1].min().round(4), X0[den][:,1].max().round(4), 'labios ini', X0[lab][:,1].min().round(4))
for n in ['D_dentes','D_gengiva','D_lingua']:
    me=bpy.data.objects[n].data; a=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',a); a=a.reshape(-1,3)
    print(n, 'y', a[:,1].min().round(4), a[:,1].max().round(4), 'z', a[:,2].min().round(4), a[:,2].max().round(4), 'x', a[:,0].min().round(3), a[:,0].max().round(3))
for n in ['G_dentes','G_gengiva','G_lingua']:
    me=bpy.data.objects[n].data; a=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',a); a=a.reshape(-1,3)
    print(n, 'y', a[:,1].min().round(4), a[:,1].max().round(4), 'z', a[:,2].min().round(4), a[:,2].max().round(4))
