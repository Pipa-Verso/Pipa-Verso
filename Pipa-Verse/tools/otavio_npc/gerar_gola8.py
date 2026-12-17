import numpy as np,sys; sys.path.insert(0,'.')
from scipy.ndimage import maximum_filter1d
from ler_obj import ler; from raio import tris,ray
D=np.load('gola_dados.npz'); TH,RN,ZG,RS,ZS=D['TH'],D['RN'],D['ZG'],D['RS'],D['ZS']
cx,cy=-0.5007,0.049; N=len(TH)
for i in range(N):
    ok=~np.isnan(RN[i]); RN[i]=np.interp(ZG,ZG[ok],RN[i][ok])
H=0.0030; T=0.0040; C=0.0004; BULGE=0.0006; OFS=0.0004
K=12; M=10; KO=14
def rn(i,z): return np.interp(z,ZG,RN[i])
def suav(a,w=5):
    k=np.ones(w)/w; return np.convolve(np.r_[a[-w:],a,a[:w]],k,'same')[w:-w]
from numpy.fft import rfft,irfft
def lowpass(a,k):
    F=rfft(a); F[k+1:]=0; return irfft(F,n=len(a))
ZSs=lowpass(suav(ZS,7),10)
RSs=lowpass(suav(RS,7),10)
HH=0.00375-0.00075*np.sin(TH)
Vc,Fc,_=ler('cam_gola.obj'); ca,cb,cc=tris(Vc,Fc)
sc=(np.maximum(ca[:,2],np.maximum(cb[:,2],cc[:,2]))>1.10)&(abs(ca[:,0]-cx)<0.15)
CA,CB,CC=ca[sc],cb[sc],cc[sc]
def sh(i,z):
    d=np.array([np.cos(TH[i]),np.sin(TH[i]),0.]); h=ray(CA,CB,CC,np.array([cx,cy,z]),d)
    if not len(h): return np.nan
    h0=h.min(); return min(h[h<h0+0.004].max(),RSs[i]+0.004)
# fundo: desce até a camiseta cobrir a pele
ZB0=ZSs-0.0027; ZBOT=ZB0.copy()
for i in range(N):
    for zq in np.arange(ZSs[i],ZSs[i]-0.012,-0.0003):
        ro=sh(i,zq)
        if not np.isnan(ro) and ro-rn(i,zq)<0.0005: ZBOT[i]=min(ZBOT[i],zq-0.002)
ZBOT=np.minimum(suav(ZBOT,9),ZB0); ZBOT=suav(ZBOT,5)
raw=np.array([max(np.nan_to_num(sh(i,ZBOT[i]),nan=0),rn(i,ZBOT[i])+C)+OFS for i in range(N)])
RB=np.maximum(raw,suav(raw,3)); RB=np.minimum(RB,raw+0.0006)
dR=np.abs(np.diff(np.r_[RB,RB[:1]]))*1000;print('RB salto max mm',round(dR.max(),2));print('fundo: desce extra max (mm)',round((ZB0-ZBOT).max()*1000,1),' RB max-min (mm)',round(RB.max()*1000,1),round(RB.min()*1000,1))
rings=[];caps=[]
for i in range(N):
    zt=ZSs[i]+HH[i]; zb=ZBOT[i]
    inner=[np.array([rn(i,z)+C,z]) for z in np.linspace(zb,zt,K+1)]
    # direção de subida do topo (últimos pontos internos) e normal para fora
    d=inner[-1]-inner[-3]; d/=np.linalg.norm(d); n=np.array([d[1],-d[0]])
    if n[0]<0: n=-n
    otop=inner[-1]+n*T; c0=inner[-1]+n*T/2
    cap=[c0+(T/2)*(-n*np.cos(f)+d*np.sin(f)) for f in np.linspace(0,np.pi,M+1)[1:-1]]
    B=np.array([RB[i],zb])
    outer=[]
    for s in np.linspace(0,1,KO+1):
        p=otop*(1-s)+B*s; tg=B-otop; nn=np.array([tg[1],-tg[0]])/np.linalg.norm(tg)
        if nn[0]<0: nn=-nn
        p=p+nn*BULGE*np.sin(np.pi*s)
        r=max(p[0],rn(i,p[1])+C)
        ro=sh(i,p[1])
        if not np.isnan(ro) and (p[1]<ZSs[i]+0.0005 or ro>r-0.0002): r=max(r,ro+OFS)
        outer.append(np.array([r,p[1]]))
    prof=inner+cap+outer
    prof=[np.array([max(p[0],rn(i,p[1])+C),p[1]]) for p in prof]
    rings.append(prof); caps.append((c0,n,d))
# face externa: envoltorio liso (nunca para dentro)
RR=np.array([[p[0] for p in pr] for pr in rings]); ZZ=np.array([[p[1] for p in pr] for pr in rings])
ko0=RR.shape[1]-KO-1
for k in range(ko0,RR.shape[1]):
    RR[:,k]=np.maximum(RR[:,k],suav(maximum_filter1d(RR[:,k],5,mode='wrap'),5))
RMIN=RR.copy()
RC_=float(sys.argv[1]) if len(sys.argv)>1 else 0.0015
for i in range(N):
    a0=ko0-3
    r=RMIN[i,a0:]; z=ZZ[i,a0:]
    s_=np.r_[0,np.cumsum(np.hypot(np.diff(r),np.diff(z)))]
    d=s_[:,None]-s_[None,:]
    env=(r[None,:]-d**2/(2*RC_)).max(1)
    RR[i,ko0:]=env[3:]
for k in range(ko0,RR.shape[1]):
    base=RR[:,k].copy()
    for it in range(20): RR[:,k]=np.maximum(suav(RR[:,k],3),base)
RCA=float(sys.argv[2]) if len(sys.argv)>2 else 0.030
def dil_ang(r):
    # dilatacao parabolica ciclica ao longo do anel (arco = r*dtheta), curvatura max 1/RCA
    n=len(r); dt=2*np.pi/n; idx=np.arange(n)
    D=(idx[:,None]-idx[None,:]+n//2)%n-n//2
    s_=D*dt*r.mean()
    return (r[None,:]-s_**2/(2*RCA)).max(1)
for k in range(ko0,RR.shape[1]): ZZ[:,k]=lowpass(suav(ZZ[:,k].copy(),5),24)
mov=0
for it in range(3):
    for i in range(N):
        d=np.array([np.cos(TH[i]),np.sin(TH[i]),0.])
        for k in range(ko0,RR.shape[1]):
            h=ray(CA,CB,CC,np.array([cx,cy,ZZ[i,k]]),d)
            f=h[(h>RR[i,k]-0.0001)&(h<RR[i,k]+0.0006)] if len(h) else h
            if len(f): RR[i,k]=f.max()+OFS; mov+=1
    for k in range(ko0,RR.shape[1]):
        RR[:,k]=dil_ang(RR[:,k])
for k in range(0,ko0):
    base=RR[:,k].copy(); zb=ZZ[:,k].copy()
    for jt in range(60): RR[:,k]=np.maximum(suav(RR[:,k],3),base)
    ZZ[:,k]=lowpass(suav(zb,5),24) if k>=K else zb
print('PASSADA FINAL pontos empurrados',mov)
rings=[[np.array([RR[i,k],ZZ[i,k]]) for k in range(RR.shape[1])] for i in range(N)]
P=len(rings[0]); V=[];VT=[]
for i in range(N):
    for (r,z) in rings[i]: V.append((cx+r*np.cos(TH[i]),cy+r*np.sin(TH[i]),z))
for i in range(N+1):
    for k in range(P): VT.append((i/N,k/(P-1)))
Fq=[]
for i in range(N):
    j=(i+1)%N
    for k in range(P):
        k2=(k+1)%P
        Fq.append(((i*P+k,i*P+k),(i*P+k2,i*P+k2),(j*P+k2,(i+1)*P+k2),(j*P+k,(i+1)*P+k)))
with open('gola_nova8.obj','w') as f:
    f.write('o Otavio_Gola_Nova\n')
    for x,y,z in V: f.write(f'v {x:.6f} {z:.6f} {-y:.6f}\n')
    for u,v in VT: f.write(f'vt {u:.6f} {v:.6f}\n')
    for q in Fq: f.write('f '+' '.join(f'{a+1}/{t+1}' for a,t in q)+'\n')
# conferências
worst=min(r-rn(i,z) for i in range(N) for (r,z) in rings[i]); print('gola x pescoco min (mm):',round(worst*1000,2))
gs=[]
for i in range(N):
    for (r,z) in rings[i][-KO-1:]:
        ro=sh(i,z)
        if not np.isnan(ro) and z<ZSs[i]: gs.append(r-ro)
gs=np.array(gs); print('face externa x camiseta (mm) min/max:',round(gs.min()*1000,2),round(gs.max()*1000,2))
pior=1
for i in range(N):
    for zq in np.arange(ZBOT[i]-0.0003,ZBOT[i]-0.01,-0.0005):
        ro=sh(i,zq)
        if not np.isnan(ro): pior=min(pior,ro-rn(i,zq))
print('abaixo da gola: camiseta - pele min (mm):',round(pior*1000,2))
# corrente: topo da gola vs antigo
iF=np.argmin(abs(TH+np.pi/2)); iB=np.argmin(abs(TH-np.pi/2))
print('topo frente/costas', (ZSs[iF]+HH[iF]).round(4),(ZSs[iB]+HH[iB]).round(4))
gb=np.array([RB[i]-np.nan_to_num(sh(i,ZBOT[i]),nan=RB[i]) for i in range(N)])
print('fundo x camiseta (mm): min',round(gb.min()*1000,2),'max',round(gb.max()*1000,2),' >1mm em',int((gb>0.001).sum()),'de',N)
for i in np.where(gb>0.001)[0][:20]: print('  ang',round(np.degrees(TH[i])),round(gb[i]*1000,2))
for i in range(N):
    for (r,z) in rings[i][-KO-1:]:
        ro=sh(i,z)
        if not np.isnan(ro) and z<ZSs[i] and r-ro>0.0015: print('  gap ang',round(np.degrees(TH[i])),'z-ZS(mm)',round((z-ZSs[i])*1000,1),'gap',round((r-ro)*1000,1),'r',round(r*1000,1),'ro',round(ro*1000,1))

virs=[]
for i in range(N):
    r=RR[i,ko0:]; z=ZZ[i,ko0:]; t=np.arctan2(np.diff(z),np.diff(r)); virs.append(np.abs(np.degrees(np.diff(np.unwrap(t)))).max())
virs=np.array(virs); print('PERFIL virada max graus',round(virs.max(),1),'em',round(np.degrees(TH[virs.argmax()])), ' media',round(virs.mean(),1))
ka=[np.abs(np.diff(np.r_[RR[:,k],RR[:1,k]],2)).max()*1000 for k in range(ko0,RR.shape[1])]; print('ANEL 2a dif max mm',round(max(ka),3))
