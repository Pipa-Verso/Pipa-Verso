# Raster 0,25 m da face de cima da calçada (Calcadas_t18) e, para cada submalha do Preenchimento_frestas, quanto dela fica
# sobre a calçada e a que altura (dy = y_preench - y_calçada). Também conta pedaços de cada submalha.
import numpy as np, pickle, collections
D=pickle.load(open("malhas.pkl","rb")); MATS=pickle.load(open("mats.pkl","rb"))
from mundo import GO, MR
RES=0.25
def tops(pos,T):
    a,b,c=pos[T[:,0]],pos[T[:,1]],pos[T[:,2]]; n=np.cross(b-a,c-a); ar=np.linalg.norm(n,axis=1)/2
    ny=np.abs(n[:,1])/(2*ar+1e-12); return a,b,c,ar,ny
def raster(pos,subs,ks):
    H={}
    for k in ks:
        T=subs[k]; a,b,c,ar,ny=tops(pos,T)
        for i in np.where((ny>0.9)&(ar>1e-6))[0]:
            P=np.array([a[i],b[i],c[i]]); x0,z0=P[:,[0,2]].min(0); x1,z1=P[:,[0,2]].max(0)
            for gx in range(int(np.floor(x0/RES)),int(np.floor(x1/RES))+1):
                for gz in range(int(np.floor(z0/RES)),int(np.floor(z1/RES))+1):
                    px,pz=(gx+.5)*RES,(gz+.5)*RES
                    # baricêntrica 2D
                    v0=P[1]-P[0]; v1=P[2]-P[0]; d=v0[0]*v1[2]-v0[2]*v1[0]
                    if abs(d)<1e-12: continue
                    u=((px-P[0][0])*v1[2]-(pz-P[0][2])*v1[0])/d; v=(v0[0]*(pz-P[0][2])-v0[2]*(px-P[0][0]))/d
                    if u>=-1e-6 and v>=-1e-6 and u+v<=1+1e-6:
                        y=P[0][1]+u*v0[1]+v*v1[1]; key=(gx,gz)
                        if key not in H or y>H[key][0]: H[key]=(y,k)
    return H
if __name__=="__main__":
    C=D["Calcadas_t18"]; H=raster(C["pos"],C["subs"],[0,1,2,3]); pickle.dump(H,open("raster_calcada.pkl","wb")); print("células de calçada",len(H))
