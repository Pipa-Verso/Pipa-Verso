import bpy, numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
d = np.load(D+"cores_vertice.npz"); co=d['co']; L=np.load(D+"rotulos.npy"); x,y,z=co.T
def pts(n):
    me=bpy.data.objects[n].data; a=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',a); return a.reshape(-1,3)
g = pts('G_rosto'); gx,gy,gz=g.T
for s in [1,-1]:
    m = (L==0)&(s*x>0.135)&(z>1.30)&(z<1.50)&(y>-0.06)&(y<0.09)
    p=co[m]; print('D orelha', s, m.sum(), 'centro', p.mean(0).round(3), 'xmax', (s*p[:,0]).max().round(3), 'z', p[:,2].min().round(3), p[:,2].max().round(3), 'y', p[:,1].min().round(3), p[:,1].max().round(3))
    m = (s*gx>0.095)&(gz>1.26)&(gz<1.42)
    p=g[m]; print('G orelha', s, m.sum(), 'centro', p.mean(0).round(3), 'xmax', (s*p[:,0]).max().round(3), 'z', p[:,2].min().round(3), p[:,2].max().round(3), 'y', p[:,1].min().round(3), p[:,1].max().round(3))
# largura da cabeça (pele/cabelo) na altura das têmporas e bochechas
for zz in [1.36,1.40,1.46,1.52,1.56]:
    m=(np.abs(z-zz)<0.004)&(L!=1)&(np.abs(y)<0.04); print('D larg pele', zz, np.abs(x[m]).max().round(3) if m.sum() else None)
    m=(np.abs(z-zz)<0.004)&(L==1); print('   cabelo', np.abs(x[m]).max().round(3) if m.sum() else None)
for zz in [1.28,1.32,1.36,1.40,1.44,1.48]:
    m=(np.abs(gz-zz)<0.004)&(np.abs(gy)<0.04); print('G larg', zz, np.abs(gx[m]).max().round(3) if m.sum() else None)
# topo e nuca
print('G topo', g[gz.argmax()].round(3), 'G nuca', g[gy.argmax()].round(3))
m=L!=6; i=np.where((z>1.3))[0]; print('D topo', co[i[z[i].argmax()]].round(3), 'D nuca', co[i[y[i].argmax()]].round(3))
# queixo de baixo: ponto mais baixo do rosto na linha média antes do pescoço
m=(np.abs(x)<0.01)&(y<-0.08)&(z>1.2)&(z<1.32); 
for zz in np.arange(1.22,1.32,0.01):
    mm=m&(np.abs(z-zz)<0.005); 
    if mm.sum(): print('D linha média baixo', round(zz,2), y[mm].min().round(3))
