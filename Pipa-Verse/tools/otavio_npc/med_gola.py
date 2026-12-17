import numpy as np,sys,os; sys.path.insert(0,'.')
from ler_obj import ler
cx,cy=-0.5007,0.049; TH=np.load('gola_dados.npz')['TH']; N=len(TH)
V,_,_=ler('gola_nova8.obj'); P=len(V)//N
R=np.hypot(V[:,0]-cx,V[:,1]-cy).reshape(N,P); Z=V[:,2].reshape(N,P); ko0=P-15
a=np.degrees(TH)
for nome,sel in (('frente',(a>-120)&(a<-60)),('lados',((a>-60)&(a<60))|(a<-120)),('costas',(a>60)&(a<120))):
    mx=0
    for k in range(P):
        d=np.roll(R[:,k],-1)-2*R[:,k]+np.roll(R[:,k],1); dz=np.roll(Z[:,k],-1)-2*Z[:,k]+np.roll(Z[:,k],1); m=np.hypot(d,dz)[sel]
        if m.max()>mx: mx=m.max(); arg=(k,round(a[sel][m.argmax()]))
    print(nome,'anel 2a dif max mm',round(mx*1000,3),arg)
M=np.array([np.abs(np.degrees(np.diff(np.unwrap(np.arctan2(np.diff(Z[i,ko0-1:]),np.diff(R[i,ko0-1:])))))) for i in range(N)])
print('perfil externo meio max graus',int(M[:,5:11].max()))
