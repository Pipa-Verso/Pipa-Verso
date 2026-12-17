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
VOLTAS=20; ANEIS=8
FOLGA=float(globals().get("FOLGA",0.006))
E=np.unique(np.sort(np.vstack([TC[:,[0,1]],TC[:,[1,2]],TC[:,[2,0]]]),axis=1),axis=0)
for k in (0,):
    vs=av.pele(k); M=av.mundo(k)
    seg=[]
    for a,b in empurrao.CADEIAS:
        Ma=M[av.idx[a]]; R=Ma[:3,:3]/np.linalg.norm(Ma[:3,:3],axis=0); oo=Ma[:3,3]
        ax=(M[av.idx[b]][:3,3]-oo)@R; ax=ax*(1+empurrao.ALONGA.get(len(seg),0)); seg.append((R,oo,ax))
    pts=np.concatenate([vs[i] for i in usar]); cad=np.concatenate([cads[i] for i in usar])
    RAD,ok=empurrao.raios(seg,pts,cad)
    q=Q[k]; pesc=M[av.idx["Neck"]][:3,3]; dsv=pesc-q[3*(nc+ng):]
    capa=q[:3*nc].reshape(-1,3).astype(float)+dsv; gola=q[3*nc:3*(nc+ng)].reshape(-1,3).astype(float)+dsv
    for kk,(a,b) in enumerate(empurrao.CADEIAS):
        fl=[0.006]*len(seg); fl[-1]=0.003
        cc=empurrao.empurrar(seg[kk:kk+1],RAD[kk:kk+1],ok[kk:kk+1],capa,fl[kk:kk+1]); mv=np.linalg.norm(cc-capa,axis=1)
        print(a,"-",b,"move %d vért, máx %.0f mm, raio máx %.0f mm"%((mv>5e-4).sum(),mv.max()*1000,RAD[kk].max()*1000))
    capa2=empurrao.empurrar_liso(seg,RAD,ok,capa,[FOLGA]*(len(seg)-1)+[0.003],E,voltas=int(globals().get('VOLTAS',8)),aneis=int(globals().get('ANEIS',4))); 
    gola2=empurrao.empurrar(seg[-1:],RAD[-1:],ok[-1:],gola,0.0045)
    l0=np.linalg.norm(capa[E[:,0]]-capa[E[:,1]],axis=1); l1=np.linalg.norm(capa2[E[:,0]]-capa2[E[:,1]],axis=1)
    rz=l1/np.maximum(l0,1e-6); bad=E[rz>1.35]; bb=bad[:,0]; print("   esticadas: pescoço(y>1.0) %d, colo/coxas(0.68-1.0) %d, abaixo %d"%((capa2[bb,1]>1.0).sum(),((capa2[bb,1]>0.68)&(capa2[bb,1]<=1.0)).sum(),(capa2[bb,1]<=0.68).sum())); print("   esticadas perto de y=%.2f..%.2f, |x|<%.2f"%(capa2[bad[:,0],1].min(),capa2[bad[:,0],1].max(),np.abs(capa2[bad[:,0],0]).max()) if len(bad) else "", "regiões", np.round(np.percentile(capa2[bad[:,0]],[10,50,90],axis=0),2).tolist() if len(bad) else ""); print("q%d aresta: esticão máx %.2fx (+%.0f mm), encolhe mín %.2fx; arestas >1.35x: %d"%(k,rz.max(),(l1-l0).max()*1000,rz.min(),(rz>1.35).sum()))
    V,F=[],[]
    for i in usar:
        T=av.malhas[i]["T"]
        if i==ic: T=np.vstack([T,rest])
        b=len(V); V.extend(map(Vector,vs[i].tolist())); F.extend((T+b).tolist())
    arv=BVHTree.FromPolygons(V,F)
    for nome,C,TT in (("pano",capa2,TC),("gola",gola2,TG)):
        pts_=[Vector(p) for p in C]; r=medir.medir(pts_,{"c":arv})["c"]
        cr=len(BVHTree.FromPolygons(pts_,TT.tolist()).overlap(arv))
        mov=np.linalg.norm((capa2-capa) if nome=="pano" else (gola2-gola),axis=1)
        print("q%3d %s: dentro=%d tri_cruzando=%d folga_min=%.1f mm | vért movidos %d, máx %.0f mm"%(k,nome,len(r[2]),cr,r[1],(mov>1e-5).sum(),mov.max()*1000))
