import pickle,numpy as np,collections,json,math,re
from shapely.geometry import Polygon, box
from shapely.affinity import rotate
from shapely.ops import unary_union
o,f=pickle.load(open('vila2.pkl','rb'))
B=json.load(open(r'D:/Pipa Verse/Pipa-Verse/tools/blocos_colisao.json',encoding='utf-8-sig'))
BL=[b for b in B if b['n']!='Cuboid_0' and max(b['sx'],b['sz'])<15 and b['sy']<30]
def apoiado(b):
    base=b['y']-b['sy']/2
    return any(o2 is not b and abs(o2['y']+o2['sy']/2-base)<0.3 and abs(o2['x']-b['x'])<=o2['sx']/2+0.5 and abs(o2['z']-b['z'])<=o2['sz']/2+0.5 for o2 in BL)
cubos=[b for b in BL if max(b['sx'],b['sz'])<=3.5 and b['sy']<=3.2 and apoiado(b)]
def lv(P,T,s):
    a,b,c=P[T[:,0]],P[T[:,1]],P[T[:,2]]
    nv=np.cross(b-a,c-a);ar=np.linalg.norm(nv,axis=1)/2;nn=nv/np.maximum(2*ar[:,None],1e-12)
    out=collections.defaultdict(list)
    for i in np.where((s*nn[:,1]>0.98)&(ar>1e-5))[0]:
        out[round(float((a[i,1]+b[i,1]+c[i,1])/3),2)].append(Polygon([(a[i,0],a[i,2]),(b[i,0],b[i,2]),(c[i,0],c[i,2])]).buffer(0))
    return {y:unary_union(v) for y,v in out.items()}
res=[]
for n in [n for n in o if re.match(r"Casa_G\d+_(Laje|Telhado)",n)]:
    P,T=o[n]
    if not T: continue
    T=np.vstack(T); U=lv(P,T,1); D=lv(P,T,-1)
    for yb in set(D)|set(U):
        base=unary_union([D.get(yb,Polygon()),U.get(yb,Polygon())])
        tops=[y for y in U if 0.1<y-yb<0.3 and U[y].area>2]
        if not tops or base.area<2: continue
        yt=min(tops,key=lambda y:abs(y-yb-0.18)); falta=base.difference(U[yt].buffer(0.002))
        for g in (falta.geoms if hasattr(falta,'geoms') else [falta]):
            if g.area<0.3: continue
            hit=[]
            for b in cubos:
                if abs((b['y']-b['sy']/2)-yt)>0.06: continue
                q=rotate(box(b['x']-b['sx']/2-0.15,b['z']-b['sz']/2-0.15,b['x']+b['sx']/2+0.15,b['z']+b['sz']/2+0.15),-b['yaw'],origin=(b['x'],b['z']))
                if q.intersects(g): hit.append(b['n'])
            res.append(dict(malha=n,yb=yb,yt=yt,area=round(g.area,2),cubo=hit,c=[round(v,2) for v in g.centroid.coords[0]]))
for r in sorted(res,key=lambda r:r['area']): print(r)
json.dump(res,open('pecas.json','w'),indent=1)
print(len(res),'pecas', sum(1 for r in res if r['cubo']),'sob cubo', len({r['malha'] for r in res if r['cubo']}),'malhas', round(sum(r['area'] for r in res if r['cubo']),1),'m2')
