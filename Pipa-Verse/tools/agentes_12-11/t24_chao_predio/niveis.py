import sys, os, numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from glb_tri import abre, tris_no
AMIN=float(os.environ.get("AMIN","0.5"))
P="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/"
for n in sys.argv[1:]:
    g,b=abre(P+n+".glb"); T=tris_no(g,b,lambda s:True)
    allv=np.concatenate([t[2].reshape(-1,3) for t in T]); mn=allv.min(0)
    print("==",n, "min", mn.round(2))
    for nome,mt,t in T:
        y=t[:,:,1]-mn[1]; nrm=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]); ar=np.linalg.norm(nrm,axis=1)/2; hz=np.abs(nrm[:,1])/(2*ar+1e-9)>0.9
        sel=hz&(y.max(1)<4)&(ar>AMIN)
        if ar[sel].sum()<20: continue
        lv={}
        for yy,a in zip(np.round(y[sel].mean(1),2),ar[sel]): lv[yy]=lv.get(yy,0)+a
        top=sorted(lv.items(),key=lambda kv:-kv[1])[:6]
        print(f"  {nome} ymin_no={y.min():.2f} ymax_no={y.max():.2f} niveis(y:m2)="+", ".join(f"{k}:{v:.0f}" for k,v in top))
