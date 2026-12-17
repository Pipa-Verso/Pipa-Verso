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

nomes={"WardrobeGear_recP0IAf80UANhM0K_0":"calça","WardrobeGear_recp9M59doG6DSaar_0":"bota","AvatarBase_recmdZ4c4ENEO817_6":"corpo"}
for k in (10,30):
    vs=av.pele(k); M=av.mundo(k); pesc=M[av.idx["Neck"]][:3,3]
    q=Q[k]; capa=q[:3*nc].reshape(-1,3).astype(float)+(pesc-q[3*(nc+ng):]); pts=[Vector(p) for p in capa]
    for nm,rot in nomes.items():
        m=av.malhas[im[nm]]; T=m["T"]
        if rot=="corpo": T=np.vstack([T,np.array(rest).reshape(-1,3)])
        arv=BVHTree.FromPolygons([Vector(p) for p in vs[im[nm]].tolist()],T.tolist())
        r=medir.medir(pts,{"c":arv})["c"]
        prof=[(arv.find_nearest(pts[i])[0]-pts[i]).length*1000 for i in r[2]]
        ys=[capa[i][1] for i in r[2]]
        print("q%d %s: %d vért dentro, prof máx %.0f mm, altura %.2f-%.2f m"%(k,rot,len(prof),max(prof) if prof else 0,min(ys) if ys else 0,max(ys) if ys else 0))
    # joelho/pé
    print("  joelhos y", round(M[av.idx["LeftLeg"]][1,3],2), "pés y", round(M[av.idx["LeftFoot"]][1,3],2))
