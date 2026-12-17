import bpy, sys, importlib, struct, re, numpy as np
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\blender")
import avatar_unity, medir, empurrao_malha as EM; importlib.reload(medir); importlib.reload(EM)
from mathutils import Vector
from mathutils.bvhtree import BVHTree
A=r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\AvatarProprio\Malhas\AvatarBase_recmdZ4c4ENEO817_%s.asset"
s=open(A%6,encoding="utf-8").read(); full=np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)",s).group(1)),"<u2").astype(int).reshape(-1,3)
raw=open(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\capa_barbearia.bytes","rb").read()
o=8; nq,nc=struct.unpack_from("<ii",raw,o); o+=8; nt=struct.unpack_from("<i",raw,o)[0]; TC=np.frombuffer(raw,"<i4",nt,o+4).reshape(-1,3); o+=4+nt*4
ng=struct.unpack_from("<i",raw,o)[0]; o+=4; nt2=struct.unpack_from("<i",raw,o)[0]; TG=np.frombuffer(raw,"<i4",nt2,o+4).reshape(-1,3); o+=4+nt2*4
Q=np.frombuffer(raw,np.float32,nq*3*(nc+ng+1),o).reshape(nq,-1)
av=avatar_unity.Avatar(); im={m["nome"]:i for i,m in enumerate(av.malhas)}
TOP="WardrobeGear_9347d7d122a19568_0"; ic=im["AvatarBase_recmdZ4c4ENEO817_6"]; corpo=av.malhas[ic]
exp=set(map(tuple,corpo["T"].tolist()))
dc=[av.nomes[corpo["ossos"][corpo["BI"][v,np.argmax(corpo["W"][v])]]] for v in range(len(corpo["V"]))]
perna=np.array([("Leg" in n or "Foot" in n or "Toe" in n or n.startswith("Hips")) for n in dc])
rest=np.array([t for t in full.tolist() if tuple(t) not in exp and not perna[t].any()]).reshape(-1,3)
usar=[i for i,m in enumerate(av.malhas) if m["nome"]!=TOP and m["papel"] not in ("cabelo","boca","olhoD","olhoE","cilios","sobrancelha")]
def _pt(m):
    out=[]
    for v in range(len(m['V'])):
        n=av.nomes[m['ossos'][m['BI'][v,np.argmax(m['W'][v])]]]
        out.append(any(x in n for x in ("Leg","Foot","Toe","Thumb","Index","Middle","Ring","Pinky")) and "UpLeg" not in n)
    return out
PNT={i:_pt(av.malhas[i]) for i in usar}
E=np.unique(np.sort(np.vstack([TC[:,[0,1]],TC[:,[1,2]],TC[:,[2,0]]]),axis=1),axis=0)
EG=np.unique(np.sort(np.vstack([TG[:,[0,1]],TG[:,[1,2]],TG[:,[2,0]]]),axis=1),axis=0)
FOLGA=0.006; QS=globals().get("QS",range(0,120,10))
tot=dict(dentro=0,cruz=0,gd=0,gc=0,esticadas=0); piores=[]
for k in QS:
    vs=av.pele(k); M=av.mundo(k)
    V,F,PONTA=[],[],[]
    for i in usar:
        T=av.malhas[i]["T"]
        if i==ic: T=np.vstack([T,rest])
        b=len(V); V.extend(map(Vector,vs[i].tolist())); F.extend((T+b).tolist()); PONTA.extend(PNT[i])
    arv=BVHTree.FromPolygons(V,F)
    q=Q[k]; pesc=M[av.idx["Neck"]][:3,3]; dsv=pesc-q[3*(nc+ng):]
    capa=q[:3*nc].reshape(-1,3).astype(float)+dsv; gola=q[3*nc:3*(nc+ng)].reshape(-1,3).astype(float)+dsv
    gola2=EM.empurrar_liso(arv,gola,0.0045,EG); from mathutils.bvhtree import BVHTree as _B
    if k==QS[0] if not isinstance(QS,range) else k==0:
        pass
    # sinal da normal do pano para FORA: no peito (frente, perto do pescoço) tem que apontar para a frente (+z)
    _c=_B.FromPolygons([Vector(p) for p in capa],TC.tolist()); _p=Vector(pesc)+Vector((0,-0.12,0.25)); _r=_c.find_nearest(_p)
    sinal=1.0 if _r[1].dot(_p-_r[0])>0 else -1.0
    BV=[v for v,d_ in zip(V,PONTA) if d_]
    capa2=EM.empurrar_liso2(arv,BV,capa,TC,sinal,FOLGA,E)
    l0=np.linalg.norm(capa[E[:,0]]-capa[E[:,1]],axis=1); l1=np.linalg.norm(capa2[E[:,0]]-capa2[E[:,1]],axis=1); rz=l1/np.maximum(l0,1e-6)
    res=[]
    for nome,C,TT in (("pano",capa2,TC),("gola",gola2,TG)):
        pts_=[Vector(p) for p in C]; r=medir.medir(pts_,{"c":arv})["c"]
        cr=len(BVHTree.FromPolygons(pts_,TT.tolist()).overlap(arv)); res.append((len(r[2]),cr,r[1]))
    mv=np.linalg.norm(capa2-capa,axis=1); mg=np.linalg.norm(gola2-gola,axis=1)
    print("sinal",sinal); print("q%3d pano: dentro=%d cruzando=%d folga_min=%.1fmm movidos=%d máx %.0fmm | esticão máx %.2fx, >1.35x: %d | gola: dentro=%d cruzando=%d folga_min=%.1fmm máx mov %.0fmm"%(
        k,res[0][0],res[0][1],res[0][2],(mv>5e-4).sum(),mv.max()*1000,rz.max(),(rz>1.35).sum(),res[1][0],res[1][1],res[1][2],mg.max()*1000))
