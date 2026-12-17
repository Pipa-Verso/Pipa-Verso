import pickle, numpy as np, sys, re
import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection
d=pickle.load(open(sys.argv[1],'rb'))
cam=np.array(eval(sys.argv[2]),float); alvo=np.array(eval(sys.argv[3]),float); out=sys.argv[4]
casas=sys.argv[5].split(',')
def cor(n):
    m=re.search(r"_([0-9a-f]{6})",n)
    if 'Laje' in n: return (0.9,0.85,0.75)
    if 'Pedras' in n: return (0.6,0.55,0.45)
    if 'Tijolo' in n: return (0.65,0.25,0.15)
    if 'lona' in n.lower() or 'Toldo' in n: return (0.15,0.25,0.7)
    if m: h=m.group(1); return tuple(int(h[i:i+2],16)/255 for i in (0,2,4))
    return (0.5,0.5,0.5)
f=alvo-cam; f/=np.linalg.norm(f); r=np.cross(np.array([0,1,0]),f); r/=np.linalg.norm(r); u=np.cross(f,r)
polys=[];cols=[];dep=[]
L=np.array([0.3,1,0.2]); L/=np.linalg.norm(L)
for n,(P,T) in d.items():
    if not any(n.startswith(c+'_') or n.startswith('Toldo_'+c) for c in casas): continue
    if not T: continue
    T=np.vstack(T); a,b,c=P[T[:,0]],P[T[:,1]],P[T[:,2]]
    nv=np.cross(b-a,c-a); ln=np.linalg.norm(nv,axis=1); nn=nv/np.maximum(ln[:,None],1e-12)
    base=np.array(cor(n))
    for i in range(len(T)):
        tri=np.array([a[i],b[i],c[i]])-cam
        z=tri@f
        if (z<0.1).any(): continue
        # backface: Unity winding -> testa as duas faces (desenha sempre)
        x=(tri@r)/z; y=(tri@u)/z
        polys.append(np.c_[x,y]); dep.append(z.mean())
        sh=0.5+0.5*abs(nn[i]@L); cols.append(np.clip(base*sh,0,1))
o=np.argsort(dep)[::-1]
fig,ax=plt.subplots(figsize=(10,5))
ax.add_collection(PolyCollection([polys[i] for i in o],facecolors=[cols[i] for i in o],edgecolors='none'))
ax.set_xlim(-0.9,0.9); ax.set_ylim(-0.45,0.45); ax.set_aspect('equal'); ax.axis('off')
plt.savefig(out,dpi=100,bbox_inches='tight')
