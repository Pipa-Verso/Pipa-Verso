import numpy as np,sys; sys.path.insert(0,'.')
_a=sys.argv; sys.argv=['g','0.0035','0.012']
exec(open('gerar_gola8.py',encoding='utf8').read().split('# conferências')[0])
sys.argv=_a
RC=0.00095; GAP=0.0004
def suav2(a,w): return suav(a,w)
def dist_seg(p,a,b):
    ab=b-a; t=np.clip(np.dot(p-a,ab)/np.dot(ab,ab),0,1); return np.linalg.norm(p-(a+t*ab))
def dprof(i,p):
    pr=rings[i]; return min(dist_seg(p,pr[k],pr[(k+1)%len(pr)]) for k in range(len(pr)))
def folga_g(i,r,z): return dprof(i,np.array([r,z]))-RC
Z=np.zeros(N)
for i in range(N):
    z=ZSs[i]+HH[i]
    while folga_g(i,rn(i,z)+RC+GAP,z)<GAP: z+=0.00002
    Z[i]=z
for it in range(30):
    Zs=lowpass(Z,6)
    lev=np.array([0.0]*N)
    for i in range(N):
        z=Zs[i]
        while folga_g(i,rn(i,z)+RC+GAP,z)<GAP: z+=0.00002
        lev[i]=z-Zs[i]
    if lev.max()<0.00003: break
    Z=Zs+lev.max()*np.exp(-((np.arange(N)-lev.argmax()+N/2)%N-N/2)**2/(2*8**2))*0+lev
    Z=np.maximum(Z,Zs)
Z=lowpass(Z,6)
CH2=[]
for i in range(N):
    z=Z[i]
    while folga_g(i,rn(i,z)+RC+GAP,z)<GAP: z+=0.00002
    CH2.append((rn(i,z)+RC+GAP,z))
CH2=np.array(CH2)
dg=np.array([dprof(i,CH2[i])-RC for i in range(N)]); ds=np.array([CH2[i,0]-RC-rn(i,CH2[i,1]) for i in range(N)])
print('corrente x gola mm min/max',round(dg.min()*1000,2),round(dg.max()*1000,2))
print('corrente x pele mm min/max',round(ds.min()*1000,2),round(ds.max()*1000,2))
print('apoio (menor das duas) max mm',round(np.minimum(dg,ds).max()*1000,2))
pts=np.array([(cx+r*np.cos(t),cy+r*np.sin(t),zz) for (r,zz),t in zip(CH2,TH)])
from numpy.fft import rfft,irfft
NS=4000
def lp(a,k):
    F=rfft(a); F[k+1:]=0; return irfft(F,n=len(a))
r0=CH2[:,0].copy(); z=CH2[:,1].copy()
KH=int(sys.argv[1]) if len(sys.argv)>1 else 32
r=r0.copy()
for it in range(80):
    r=np.maximum(lp(r,KH),r0)
r=lp(r,KH); r=r+max(0,(r0-r).max())+0.0002
print('KH',KH,'flutua max mm',round((r-r0).max()*1000,2),'medio',round((r-r0).mean()*1000,2))
pts=np.array([(cx+r[i]*np.cos(TH[i]),cy+r[i]*np.sin(TH[i]),z[i]) for i in range(N)])
from scipy.interpolate import CubicSpline
P=np.vstack([pts,pts[:1]])
seg=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]
cs=CubicSpline(seg,P,bc_type='periodic')
Pd=cs(np.linspace(0,seg[-1],NS,endpoint=False))
L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(np.vstack([Pd,Pd[:1]]),axis=0),axis=1))]
print('comprimento (m)',L[-1].round(3))
RF=0.00040; RH=0.00055; PITCH=L[-1]/round(L[-1]/0.0020); S=8
print('passo (mm)',round(PITCH*1000,3),'voltas',round(L[-1]/PITCH,3))
V=[];Fs=[]
for fio in range(2):
    base=len(V)
    for i in range(NS):
        tg=Pd[(i+1)%NS]-Pd[i-1]; tg/=np.linalg.norm(tg)
        b1=np.cross(tg,[0,0,1.]); b1/=np.linalg.norm(b1); b2=np.cross(b1,tg)
        ph=2*np.pi*L[i]/PITCH+np.pi*fio; c=Pd[i]+RH*(np.cos(ph)*b1+np.sin(ph)*b2)
        for k in range(S):
            a=2*np.pi*k/S; V.append(c+RF*(np.cos(a)*b1+np.sin(a)*b2))
    for i in range(NS):
        j=(i+1)%NS
        for k in range(S):
            k2=(k+1)%S; Fs.append((base+i*S+k,base+j*S+k,base+j*S+k2,base+i*S+k2))
with open('corrente_nova10.obj','w') as f:
    f.write('o Otavio_Corrente_Nova\n')
    for x,y,zq in V: f.write(f'v {x:.6f} {zq:.6f} {-y:.6f}\n')
    for q in Fs: f.write('f '+' '.join(str(a+1) for a in q)+'\n')
iF=np.argmin(abs(TH+np.pi/2)); print('frente: corrente z',CH2[iF].round(4),' topo gola',(ZSs[iF]+HH[iF]).round(4))

T=np.diff(np.vstack([Pd,Pd[:1]]),axis=0); dsm=np.linalg.norm(T,axis=1); T/=dsm[:,None]
ang=np.degrees(np.arccos(np.clip((T*np.roll(T,-1,0)).sum(1),-1,1)))
print('virada max graus/amostra',round(ang.max(),3),' graus/mm',round((ang/(dsm*1000)).max(),2))
# folga final no eixo amostrado (NS)
thp=np.arctan2(Pd[:,1]-cy,Pd[:,0]-cx); worst_g=9;worst_s=9;mx=0
for j in range(0,NS,5):
    i=np.argmin(abs(((TH-thp[j]+np.pi)%(2*np.pi))-np.pi)); r=np.hypot(Pd[j,0]-cx,Pd[j,1]-cy); z=Pd[j,2]
    g=folga_g(i,r,z); sk=r-RC-rn(i,z); worst_g=min(worst_g,g); worst_s=min(worst_s,sk); mx=max(mx,min(g,sk))
print('FINAL corrente x gola min mm',round(worst_g*1000,2),' x pele min mm',round(worst_s*1000,2),' apoio max (menor das duas) mm',round(mx*1000,2))
