import re,os,collections,sys
root="D:/Pipa Verse/PipaVerse-Web/"
cand={}
for l in open("D:/Pipa Verse/Pipa-Verse/tools/web/malhas_glb_candidatas.txt",encoding="utf-8"):
    k,n,p,nm=l.rstrip("\n").split("\t"); cand[k]=(int(n),p)
rx_mc=re.compile(r"^MeshCollider:\s*$")
rx_mesh=re.compile(r"m_Mesh: \{fileID: (-?\d+), guid: ([0-9a-f]{32})")
def varrer(path):
    col=set(); mf=collections.Counter()
    tipo=None
    with open(path,encoding="utf-8",errors="replace") as f:
        for l in f:
            if l.startswith("--- !u!"): tipo=None; continue
            if tipo is None and l and not l.startswith(" "):
                tipo=l.strip().rstrip(":"); continue
            if "m_Mesh: {fileID" in l:
                m=rx_mesh.search(l)
                if m:
                    k=m.group(2)+":"+m.group(1)
                    if tipo=="MeshCollider": col.add(k)
                    elif tipo=="MeshFilter": mf[k]+=1
    return col,mf
tot_col=set(); tot_mf=collections.Counter()
arqs=["Assets/PipaVerse/Cenas/ReeloCity.unity"]
for d,_,fs in os.walk(root+"Assets"):
    for f in fs:
        if f.endswith(".prefab"): arqs.append(os.path.relpath(os.path.join(d,f),root).replace("\\","/"))
for a in arqs:
    c,m=varrer(root+a); tot_col|=c; tot_mf.update(m)
cc=[k for k in tot_col if k in cand]
print("MeshCollider com malha candidata:",len(cc), round(sum(cand[k][0] for k in cc)/1048576,1),"MB")
mm=[k for k in tot_mf if k in cand]
print("MeshFilter explícito (sobrescrito) com candidata:",len(mm), round(sum(cand[k][0] for k in mm)/1048576,1),"MB")
g=collections.Counter()
for k in cc: g[cand[k][1].split("/")[3]]+=cand[k][0]/1048576
print({a:round(b,1) for a,b in g.most_common(12)})
