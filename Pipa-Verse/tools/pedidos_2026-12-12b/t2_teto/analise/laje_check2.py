import pickle,numpy as np,collections,sys,re
from shapely.geometry import Polygon
from shapely.ops import unary_union
o,f=pickle.load(open('vila2.pkl','rb'))
def lv(P,T,s):
    a,b,c=P[T[:,0]],P[T[:,1]],P[T[:,2]]
    nv=np.cross(b-a,c-a);ar=np.linalg.norm(nv,axis=1)/2;nn=nv/np.maximum(2*ar[:,None],1e-12)
    out=collections.defaultdict(list)
    for i in np.where((s*nn[:,1]>0.98)&(ar>1e-5))[0]:
        out[round(float((a[i,1]+b[i,1]+c[i,1])/3),2)].append(Polygon([(a[i,0],a[i,2]),(b[i,0],b[i,2]),(c[i,0],c[i,2])]).buffer(0))
    return {y:unary_union(v) for y,v in out.items()}
nomes=sys.argv[1:] or [n for n in o if re.match(r"Casa_G\d+_(Laje|Telhado)",n)]
tot=0;lst=[]
for n in nomes:
    P,T=o[n]
    if not T: continue
    T=np.vstack(T); U=lv(P,T,1); D=lv(P,T,-1)
    for yb in set(D)|set(U):
        base=unary_union([D.get(yb,Polygon()),U.get(yb,Polygon())])
        tops=[y for y in U if 0.1<y-yb<0.3 and U[y].area>2]
        if not tops or base.area<2: continue
        yt=min(tops,key=lambda y:abs(y-yb-0.18)); falta=base.difference(U[yt].buffer(0.002))
        pec=[g for g in (falta.geoms if hasattr(falta,'geoms') else [falta]) if g.area>0.3]
        if len(sys.argv)>1: print(n,'fundo',yb,round(base.area,2),'topo',yt,round(U[yt].area,2),'falta',round(falta.area,2), 'ups',{k:round(v.area,1) for k,v in U.items()})
        if pec: lst.append((n,yb,yt,round(sum(g.area for g in pec),2),len(pec)))
for x in lst: print(x)
print(len(lst),'lajes/telhados com topo faltando; area',round(sum(x[3] for x in lst),1))
