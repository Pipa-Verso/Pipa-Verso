import bpy, sys, importlib, struct, numpy as np, os
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\blender")
import avatar_unity, medir; importlib.reload(medir)
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D=avatar_unity.DADOS
for k in (10,30):
    r=open(os.path.join(D,"teste_q%d.bin"%k),"rb").read(); o=0
    def LV():
        global o; n=struct.unpack_from("<i",r,o)[0]; o+=4; a=np.frombuffer(r,"<f4",3*n,o).reshape(n,3).astype(float); o+=12*n; return a
    def LI():
        global o; n=struct.unpack_from("<i",r,o)[0]; o+=4; a=np.frombuffer(r,"<i4",n,o).copy(); o+=4*n; return a
    V=LV(); F=LI().reshape(-1,3); o+=len(V); capa=LV(); gola=LV(); TC=LI().reshape(-1,3); TG=LI().reshape(-1,3)
    out=np.frombuffer(open(os.path.join(D,"teste_cs_q%d.bin"%k),"rb").read(),"<f4").reshape(-1,3).astype(float)
    c2=out[:len(capa)]; g2=out[len(capa):]
    arv=BVHTree.FromPolygons([Vector(p) for p in V],F.tolist())
    E=np.unique(np.sort(np.vstack([TC[:,[0,1]],TC[:,[1,2]],TC[:,[2,0]]]),axis=1),axis=0)
    rz=np.linalg.norm(c2[E[:,0]]-c2[E[:,1]],axis=1)/np.maximum(np.linalg.norm(capa[E[:,0]]-capa[E[:,1]],axis=1),1e-6)
    for nome,C,TT,C0 in (("pano",c2,TC,capa),("gola",g2,TG,gola)):
        pts=[Vector(p) for p in C]; m=medir.medir(pts,{"c":arv})["c"]
        cr=len(BVHTree.FromPolygons(pts,TT.tolist()).overlap(arv)); mv=np.linalg.norm(C-C0,axis=1)
        print("C# q%d %s: dentro=%d cruzando=%d folga_min=%.1f mm | movidos %d máx %.0f mm"%(k,nome,len(m[2]),cr,m[1],(mv>5e-4).sum(),mv.max()*1000))
    print("   esticão máx %.2fx, arestas >1.35x: %d"%(rz.max(),(rz>1.35).sum()))
