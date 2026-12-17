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
import os
for k in (10,30):
    vs=av.pele(k); M=av.mundo(k)
    V,F,PO=[],[],[]
    for i in usar:
        T=av.malhas[i]["T"]
        if i==ic: T=np.vstack([T,rest])
        F.append(T+len(V)); V.extend(vs[i].tolist()); PO.extend(PNT[i])
    F=np.vstack(F)
    q=Q[k]; pesc=M[av.idx["Neck"]][:3,3]; dsv=pesc-q[3*(nc+ng):]
    capa=q[:3*nc].reshape(-1,3).astype(float)+dsv; gola=q[3*nc:3*(nc+ng)].reshape(-1,3).astype(float)+dsv
    with open(os.path.join(avatar_unity.DADOS,"teste_q%d.bin"%k),"wb") as f:
        for arr in (np.array(V),):
            f.write(struct.pack("<i",len(arr))); f.write(arr.astype("<f4").tobytes())
        f.write(struct.pack("<i",F.size)); f.write(F.astype("<i4").tobytes())
        f.write(np.array(PO,dtype=np.uint8).tobytes())
        for arr in (capa,gola):
            f.write(struct.pack("<i",len(arr))); f.write(arr.astype("<f4").tobytes())
        for arr in (TC,TG):
            f.write(struct.pack("<i",arr.size)); f.write(arr.astype("<i4").tobytes())
        f.write(pesc.astype("<f4").tobytes())
    print("gravado q",k,len(V),F.shape,sum(PO))
