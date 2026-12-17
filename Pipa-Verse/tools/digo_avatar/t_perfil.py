import bpy, numpy as np
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
def pts(nome):
    me = bpy.data.objects[nome].data
    co = np.empty(len(me.vertices)*3, np.float32); me.vertices.foreach_get('co', co); return co.reshape(-1,3)
dg = np.load(D+"cores_vertice.npz")['co']; L = np.load(D+"rotulos.npy")
gr = pts('G_rosto'); gc = pts('G_corpo')
def perfil(P, z0, z1, passo=0.01, larg=0.006):
    out=[]
    for z in np.arange(z0, z1, passo):
        s = (np.abs(P[:,0])<larg)&(np.abs(P[:,2]-z)<passo/2)
        if s.sum(): out.append((round(z,3), round(P[s,1].min(),3), round(P[s,1].max(),3)))
    return out
print('GENIES rosto perfil z, yfrente, ytras'); 
for r in perfil(np.vstack([gr,gc]), 1.10, 1.52): print(r)
print('DIGO perfil')
for r in perfil(dg, 1.20, 1.63): print(r)
for nm in ['G_olhoD','G_olhoE']:
    p = pts(nm); print(nm, p.mean(0).round(4), 'frente', p[p[:,1].argmin()].round(4), 'raio', ((p-p.mean(0))**2).sum(1).max()**.5)
for s,lab in [(1,'E(+x)'),(-1,'D(-x)')]:
    m = (L==6)&(np.sign(dg[:,0])==s); p = dg[m]
    print('digo olho', lab, p.mean(0).round(4), 'larg x', (p[:,0].max()-p[:,0].min()).round(3), 'alt z', (p[:,2].max()-p[:,2].min()).round(3), 'yfrente', p[:,1].min().round(3))
    m = (L==7)&(np.sign(dg[:,0])==s); p = dg[m]; print('digo sobrancelha', lab, p.mean(0).round(4))
def larg(P, z, dz=0.01):
    s = np.abs(P[:,2]-z)<dz; return P[s,0].min().round(3), P[s,0].max().round(3)
for z in [1.30,1.33,1.36,1.40,1.44,1.48]: print('G larg', z, larg(gr,z))
for z in [1.36,1.40,1.44,1.48,1.52,1.56]: print('D larg', z, larg(dg[dg[:,2]>1.3],z))
print('G topo', gr[:,2].max(), 'D topo', dg[:,2].max())
