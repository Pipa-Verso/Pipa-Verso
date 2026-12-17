"""Faixas das mangas v2 (10/12/2026): apaga as faixas antigas (fora da pipa) e repinta 2 faixas creme largas
pela distancia 3D ate a bainha da manga (OBJ exportado com modificadores). Medidas da ficha: bainha 6 mm,
faixa 9 mm, vao 7 mm, faixa 9 mm. Uso: python faixas_manga_v2.py camiseta.obj in.png out.png"""
import numpy as np, sys
from PIL import Image
from scipy import ndimage

OBJ = sys.argv[1]; SRC = sys.argv[2]; DST = sys.argv[3]
V=[];VT=[];F=[]
for ln in open(OBJ):
    p=ln.split()
    if not p: continue
    if p[0]=='v': V.append([float(x) for x in p[1:4]])
    elif p[0]=='vt': VT.append([float(x) for x in p[1:3]])
    elif p[0]=='f':
        F.append([(int(q.split('/')[0])-1,int(q.split('/')[1])-1) for q in p[1:]])
V=np.array(V);VT=np.array(VT)
print('bbox',V.min(0),V.max(0))

im=np.array(Image.open(SRC).convert('RGBA')).astype(float)
H,W=im.shape[:2]
blue=np.array([37,56,155.]);cream=np.array([228,210,165.])
rgb=im[...,:3]
from scipy.ndimage import binary_dilation
iscream=np.abs(rgb-blue).sum(-1)>12
iscream=binary_dilation(iscream,iterations=3)
keep=np.zeros((H,W),bool);keep[600:950,600:1000]=True
rgb[iscream&~keep]=blue

# sleeve detection: |x| beyond torso
X=V[:,0]-(V[:,0].min()+V[:,0].max())/2
torso=0.165
STRIPES=[(0.006,0.015),(0.022,0.031)]  # meters from hem edge
dmap=np.full((H,W),np.nan)
for side in (1,-1):
    idx=np.where(side*X>torso)[0]
    # boundary edges
    from collections import Counter
    ec=Counter()
    for f in F:
        vi=[a for a,b in f]
        for k in range(len(vi)):
            e=tuple(sorted((vi[k],vi[(k+1)%len(vi)]))); ec[e]+=1
    bverts=set()
    for e,cnt in ec.items():
        if cnt==1 and side*X[e[0]]>torso and side*X[e[1]]>torso: bverts.update(e)
    bv=np.array(sorted(bverts))
    hem=V[bv[side*X[bv]>side*X[bv].max()*side-0.0 - 0.06]] if False else None
    xb=side*X[bv]
    hem=V[bv[xb>xb.max()-0.045]]
    hc=hem.mean(0); _,_,hv=np.linalg.svd(hem-hc); n=hv[2]
    if n[0]*side<0: n=-n
    print('side',side,'hem n',n.round(3),'hem pts',len(hem),'xb',xb.min().round(3),xb.max().round(3))
    # distancia minima ate a borda da bainha (polilinha amostrada)
    from scipy.spatial import cKDTree
    # laço de borda inteiro da abertura da manga: componente conexa de arestas de borda com maior X medio
    bedges=[e for e,cnt in ec.items() if cnt==1 and side*X[e[0]]>torso-0.03 and side*X[e[1]]>torso-0.03]
    par={}
    def fnd(a):
        while par.setdefault(a,a)!=a:
            par[a]=par[par[a]]; a=par[a]
        return a
    for a_,b_ in bedges: par[fnd(a_)]=fnd(b_)
    comp={}
    for a_,b_ in bedges: comp.setdefault(fnd(a_),[]).append((a_,b_))
    loop=max(comp.values(),key=lambda es: np.mean([side*X[a_] for a_,b_ in es]) if len(es)>20 else -9)
    print('laço da manga: arestas',len(loop))
    pts=[]
    for a_,b_ in loop:
        for t_ in np.linspace(0,1,12): pts.append(V[a_]*(1-t_)+V[b_]*t_)
    tree=cKDTree(np.array(pts)); d,_=tree.query(V)
    # rasterize faces of this sleeve
    for f in F:
        vi=[a for a,b in f]
        if not all(side*X[i]>torso-0.02 for i in vi): continue
        tris=[(f[0],f[k],f[k+1]) for k in range(1,len(f)-1)]
        for t in tris:
            uv=np.array([VT[b] for a,b in t]); dd=np.array([d[a] for a,b in t])
            px=uv[:,0]*W-0.5; py=(1-uv[:,1])*H-0.5
            x0,x1=int(np.floor(px.min())),int(np.ceil(px.max()))
            y0,y1=int(np.floor(py.min())),int(np.ceil(py.max()))
            x0=max(x0,0);y0=max(y0,0);x1=min(x1,W-1);y1=min(y1,H-1)
            if x1<x0 or y1<y0: continue
            gx,gy=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1))
            den=(py[1]-py[2])*(px[0]-px[2])+(px[2]-px[1])*(py[0]-py[2])
            if abs(den)<1e-12: continue
            l0=((py[1]-py[2])*(gx-px[2])+(px[2]-px[1])*(gy-py[2]))/den
            l1=((py[2]-py[0])*(gx-px[2])+(px[0]-px[2])*(gy-py[2]))/den
            l2=1-l0-l1
            m=(l0>=-0.02)&(l1>=-0.02)&(l2>=-0.02)
            val=l0*dd[0]+l1*dd[1]+l2*dd[2]
            sub=dmap[y0:y1+1,x0:x1+1]
            sub[m]=val[m]
covered=~np.isnan(dmap)
print('texels',covered.sum())
# bleed d values 6 px outward
inds=ndimage.distance_transform_edt(~covered,return_distances=False,return_indices=True)
dist=ndimage.distance_transform_edt(~covered)
dfull=dmap[inds[0],inds[1]]
use=dist<=6
# texel size in meters ~ estimate gradient for antialias
gy_,gx_=np.gradient(np.where(use,dfull,0))
pix=np.clip(np.hypot(gx_,gy_),1e-5,0.003)
t=np.zeros((H,W))
for a,b in STRIPES:
    s=np.minimum(dfull-a,b-dfull)/pix  # signed px distance inside band
    t=np.maximum(t,np.clip(s+0.5,0,1))
t[~use]=0
rgb[:]=rgb*(1-t[...,None])+cream*t[...,None]
im[...,:3]=rgb
Image.fromarray(im.clip(0,255).astype(np.uint8)).save(DST)
print('ok')
