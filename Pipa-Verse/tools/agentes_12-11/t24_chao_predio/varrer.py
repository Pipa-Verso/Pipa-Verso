# t24: para cada .glb do Centro, peças de "chão" (nós inteiros baixos e largos) e nós mistos com muita área horizontal baixa
import sys, glob, os, numpy as np
sys.path.insert(0,'.')
from glb_tri import abre, tris_no
for p in sys.argv[1:]:
    g,b=abre(p); T=tris_no(g,b,lambda s:True)
    if not T: continue
    allv=np.concatenate([t[2].reshape(-1,3) for t in T]); mn=allv.min(0); mx=allv.max(0); fp=(mx[0]-mn[0])*(mx[2]-mn[2])
    linhas=[]
    for nome,mt,t in T:
        y=t[:,:,1]-mn[1]; nrm=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]); ar=np.linalg.norm(nrm,axis=1)/2; hz=np.abs(nrm[:,1])/(2*ar+1e-9)>0.9
        low=y.max(1)<1.2; ah=ar[low&hz].sum()
        if ah>0.10*fp: linhas.append(f"   {nome}[{mt}] tri={len(t)} baixos={low.sum()} areaHorizBaixa={ah:.0f} ({100*ah/fp:.0f}% do lote) ytop_no={y.max():.2f}")
    print(f"{os.path.basename(p)} lote={mx[0]-mn[0]:.1f}x{mx[2]-mn[2]:.1f} alt={mx[1]-mn[1]:.1f}"); print("\n".join(linhas))
