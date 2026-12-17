import bpy, sys, importlib, struct, numpy as np, os
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\blender")
import avatar_unity, empurrao_malha as EM; importlib.reload(EM)
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D=avatar_unity.DADOS; k=30
r=open(os.path.join(D,"teste_q%d.bin"%k),"rb").read(); o=0
def LV():
    global o; n=struct.unpack_from("<i",r,o)[0]; o+=4; a=np.frombuffer(r,"<f4",3*n,o).reshape(n,3).astype(float); o+=12*n; return a
def LI():
    global o; n=struct.unpack_from("<i",r,o)[0]; o+=4; a=np.frombuffer(r,"<i4",n,o).copy(); o+=4*n; return a
V=LV(); F=LI().reshape(-1,3); PO=np.frombuffer(r,np.uint8,len(V),o).astype(bool); o+=len(V); capa=LV(); gola=LV(); TC=LI().reshape(-1,3); TG=LI().reshape(-1,3)
pesc=np.frombuffer(r,"<f4",3,o)
arv=BVHTree.FromPolygons([Vector(p) for p in V],F.tolist())
_c=BVHTree.FromPolygons([Vector(p) for p in capa],TC.tolist()); _p=Vector(pesc)+Vector((0,-0.12,0.25)); _r=_c.find_nearest(_p)
sinal=1.0 if _r[1].dot(_p-_r[0])>0 else -1.0
Q,n1=EM.empurrar(arv,capa,0.006); Q2,n2=EM.cutucar([Vector(V[i]) for i in np.where(PO)[0]],Q,TC,sinal,0.006)
print("py sinal",sinal,"empurrados",n1,"cutucados",n2,"movidos", (np.linalg.norm(Q2-capa,axis=1)>5e-4).sum(), "ponta",PO.sum(), "pesc",pesc)
cs=np.frombuffer(open(os.path.join(D,"dbg_emp_q30.bin"),"rb").read(),"<f4").reshape(-1,3).astype(float)
dif=np.linalg.norm(cs-Q,axis=1); idx=np.argsort(-dif)[:8]
print("dif máx %.1f mm, >1mm: %d"%(dif.max()*1000,(dif>1e-3).sum()))
for i in idx:
    p=Vector(capa[i]); c,n,f,d=arv.find_nearest(p,0.06)
    print(i, "orig",np.round(capa[i],3),"py",np.round(Q[i],3),"cs",np.round(cs[i],3),"py d=%.1fmm s=%.1fmm face %s"%(d*1000,(p-c).dot(n)*1000,f), "tri",F[f], "normal",np.round(n,2))
