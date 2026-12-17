# Capa gravada x avatar próprio SEM a peça de cima (moletom): corpo com o tronco/braços restaurados + calça + bota + cabeça
import bpy, sys, importlib, struct, re, numpy as np
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\blender")
import avatar_unity, medir; importlib.reload(medir)
from mathutils import Vector
from mathutils.bvhtree import BVHTree
A=r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\AvatarProprio\Malhas\AvatarBase_recmdZ4c4ENEO817_%s.asset"
def idxbuf(k):
    s=open(A%k,encoding="utf-8").read(); h=re.search(r"m_IndexBuffer: ([0-9a-f]+)",s).group(1)
    return np.frombuffer(bytes.fromhex(h),"<u2").astype(int).reshape(-1,3)
raw=open(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\capa_barbearia.bytes","rb").read()
o=8; nq,nc=struct.unpack_from("<ii",raw,o); o+=8; nt=struct.unpack_from("<i",raw,o)[0]; TC=np.frombuffer(raw,"<i4",nt,o+4).reshape(-1,3); o+=4+nt*4
ng=struct.unpack_from("<i",raw,o)[0]; o+=4; nt2=struct.unpack_from("<i",raw,o)[0]; o+=4+nt2*4
Q=np.frombuffer(raw,np.float32,nq*3*(nc+ng+1),o).reshape(nq,-1)
av=avatar_unity.Avatar()
im={m["nome"]:i for i,m in enumerate(av.malhas)}
corpo=av.malhas[im["AvatarBase_recmdZ4c4ENEO817_6"]]
full=idxbuf(6); exp=set(map(tuple,corpo["T"].tolist()))
dom=np.array([av.nomes[corpo["ossos"][corpo["BI"][v,np.argmax(corpo["W"][v])]]] for v in range(len(corpo["V"]))])
perna=np.array([("Leg" in n or "Foot" in n or "Toe" in n or n.startswith("Hips")) for n in dom])
rest=[t for t in full.tolist() if tuple(t) not in exp and not perna[t].any()]
print("corpo: exportado %d tri, original %d, restaurados (tronco/braços sob o moletom) %d"%(len(exp),len(full),len(rest)))
TOP="WardrobeGear_9347d7d122a19568_0"
def nome_regiao(p, M):
    y=p[1]
    return y
res=[]
for k in range(0,120,10):
    vs=av.pele(k); M=av.mundo(k)
    V,F=[],[]
    def add(P,T):
        b=len(V); V.extend(map(Vector,P.tolist())); F.extend((T+b).tolist())
    for i,m in enumerate(av.malhas):
        if m["nome"]==TOP or m["papel"] in ("cabelo","boca","olhoD","olhoE","cilios","sobrancelha"): continue
        T=m["T"]
        if i==im["AvatarBase_recmdZ4c4ENEO817_6"]: T=np.vstack([T,np.array(rest).reshape(-1,3)])
        add(vs[i],T)
    arv=BVHTree.FromPolygons(V,F)
    q=Q[k]; capa=q[:3*nc].reshape(-1,3).astype(float); pn=q[3*(nc+ng):]
    pesc=M[av.idx["Neck"]][:3,3]; capa=capa+(pesc-pn)
    pts=[Vector(p) for p in capa]
    r=medir.medir(pts,{"c":arv})["c"]
    # região de cada vértice dentro, e profundidade
    reg={}
    for i in r[2]:
        p=pts[i]; f=arv.find_nearest(p); d=(f[0]-p).length*1000
        # quem é: osso dominante mais perto entre perna/tronco/braço
        cand={n:np.linalg.norm(capa[i]-M[av.idx[n]][:3,3]) for n in ("Spine2","LeftArm","RightArm","LeftForeArm","RightForeArm","LeftHand","RightHand","LeftUpLeg","RightUpLeg","LeftLeg","RightLeg","LeftFoot","RightFoot","Neck","Hips")}
        n=min(cand,key=cand.get); reg.setdefault(n,[]).append(d)
    # triângulos da capa cruzando o corpo
    cap=BVHTree.FromPolygons(pts,TC.tolist())
    cruz=len(cap.overlap(arv))
    res.append((k,len(r[2]),cruz,{n:(len(v),round(max(v))) for n,v in reg.items()}, round(r[1],1)))
for x in res: print("q%d dentro=%d tri_cruzando=%d folga_min_fora=%.1fmm regiões(n,prof máx mm)=%s"%(x[0],x[1],x[2],x[4],x[3]))
