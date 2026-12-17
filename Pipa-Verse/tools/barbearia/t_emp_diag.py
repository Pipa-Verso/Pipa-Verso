import bpy, sys, importlib, struct, re, numpy as np
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\blender")
import avatar_unity, medir, empurrao; importlib.reload(medir); importlib.reload(empurrao)
from mathutils import Vector
from mathutils.bvhtree import BVHTree
A=r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\AvatarProprio\Malhas\AvatarBase_recmdZ4c4ENEO817_%s.asset"
s=open(A%6,encoding="utf-8").read(); full=np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)",s).group(1)),"<u2").astype(int).reshape(-1,3)
raw=open(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\capa_barbearia.bytes","rb").read()
o=8; nq,nc=struct.unpack_from("<ii",raw,o); o+=8; nt=struct.unpack_from("<i",raw,o)[0]; TC=np.frombuffer(raw,"<i4",nt,o+4).reshape(-1,3); o+=4+nt*4
ng=struct.unpack_from("<i",raw,o)[0]; o+=4; nt2=struct.unpack_from("<i",raw,o)[0]; TG=np.frombuffer(raw,"<i4",nt2,o+4).reshape(-1,3); o+=4+nt2*4
Q=np.frombuffer(raw,np.float32,nq*3*(nc+ng+1),o).reshape(nq,-1)
av=avatar_unity.Avatar(); im={m["nome"]:i for i,m in enumerate(av.malhas)}
TOP="WardrobeGear_9347d7d122a19568_0"; ic=im["AvatarBase_recmdZ4c4ENEO817_6"]
corpo=av.malhas[ic]
exp=set(map(tuple,corpo["T"].tolist()))
def domn(m): return [av.nomes[m["ossos"][m["BI"][v,np.argmax(m["W"][v])]]] for v in range(len(m["V"]))]
dc=np.array(domn(corpo)); perna=np.array([("Leg" in n or "Foot" in n or "Toe" in n or n.startswith("Hips")) for n in dc])
rest=np.array([t for t in full.tolist() if tuple(t) not in exp and not perna[t].any()]).reshape(-1,3)
usar=[i for i,m in enumerate(av.malhas) if m["nome"]!=TOP and m["papel"] not in ("cabelo","boca","olhoD","olhoE","cilios","sobrancelha")]
cads={i:np.array([empurrao.cadeia_do_osso(n) for n in domn(av.malhas[i])]) for i in usar}
FOLGA=float(globals().get("FOLGA",0.006))
for k in (5,30):
    vs=av.pele(k); M=av.mundo(k)
    seg=[]
    for a,b in empurrao.CADEIAS:
        Ma=M[av.idx[a]]; R=Ma[:3,:3]/np.linalg.norm(Ma[:3,:3],axis=0); oo=Ma[:3,3]
        seg.append((R,oo,(M[av.idx[b]][:3,3]-oo)@R))
    pts=np.concatenate([vs[i] for i in usar]); cad=np.concatenate([cads[i] for i in usar])
    RAD,ok=empurrao.raios(seg,pts,cad)
    q=Q[k]; pesc=M[av.idx["Neck"]][:3,3]; dsv=pesc-q[3*(nc+ng):]
    capa=q[:3*nc].reshape(-1,3).astype(float)+dsv; gola=q[3*nc:3*(nc+ng)].reshape(-1,3).astype(float)+dsv
    capa2=empurrao.empurrar(seg,RAD,ok,capa,FOLGA); 
    seg_n=[seg[-1]]; gola2=empurrao.empurrar(seg_n,RAD[-1:],ok[-1:],gola,0.0045)
    V,F,DOM=[],[],[]
    for i in usar:
        T=av.malhas[i]["T"]
        if i==ic: T=np.vstack([T,rest])
        b=len(V); V.extend(map(Vector,vs[i].tolist())); F.extend((T+b).tolist()); dn=domn(av.malhas[i]); DOM.extend([av.malhas[i]['nome'][-6:]+':'+dn[t[0]] for t in T])
    arv=BVHTree.FromPolygons(V,F)
    for nome,C,TT in (("pano",capa2,TC),("gola",gola2,TG)):
        pts_=[Vector(p) for p in C]; r=medir.medir(pts_,{"c":arv})["c"]
        ov=BVHTree.FromPolygons(pts_,TT.tolist()).overlap(arv); cr=len(ov)
        from collections import Counter
        print(nome,"cruzam:",Counter(DOM[b] for a,b in ov).most_common(8))
        print(nome,"dentro em:",Counter(DOM[arv.find_nearest(pts_[i])[2]] for i in r[2]).most_common(8))
        mov=np.linalg.norm((capa2-capa) if nome=="pano" else (gola2-gola),axis=1)
        print("q%3d %s: dentro=%d tri_cruzando=%d folga_min=%.1f mm | vért movidos %d, máx %.0f mm"%(k,nome,len(r[2]),cr,r[1],(mov>1e-5).sum(),mov.max()*1000))
