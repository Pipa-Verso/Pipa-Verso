# Mede, sem Unity, quais malhas candidatas (glb) a cena ReeloCity usa por MeshFilter e quais têm MeshCollider.
import re,os,collections,json
root="D:/Pipa Verse/PipaVerse-Web/"
cand={}
for l in open("D:/Pipa Verse/Pipa-Verse/tools/web/malhas_glb_candidatas.txt",encoding="utf-8"):
    k,n,p,nm=l.rstrip("\n").split("\t"); cand[k]=(int(n),p,nm)
porGuid=collections.defaultdict(list)
for k in cand: porGuid[k.split(":")[0]].append(k)
guid2path={}
for d,_,fs in os.walk(root+"Assets"):
    for f in fs:
        if f.endswith((".prefab.meta",".glb.meta",".gltf.meta")):
            p=os.path.join(d,f)
            for l in open(p,encoding="utf-8",errors="replace"):
                if l.startswith("guid:"): guid2path[l.split()[1]]=os.path.relpath(p[:-5],root).replace("\\","/"); break
rx_src=re.compile(r"m_SourcePrefab: \{fileID: -?\d+, guid: ([0-9a-f]{32})")
rx_mesh=re.compile(r"m_Mesh: \{fileID: (-?\d+), guid: ([0-9a-f]{32})")
rx_mod=re.compile(r"objectReference: \{fileID: (-?\d+), guid: ([0-9a-f]{32})")
cache={}
def varrer(path):
    if path in cache: return cache[path]
    src=collections.Counter(); col=set(); mf=set(); mods=set(); tipo=None; prop=None
    with open(root+path,encoding="utf-8",errors="replace") as f:
        for l in f:
            if l.startswith("--- !u!"): tipo=None; continue
            if tipo is None and l and not l.startswith(" "): tipo=l.strip().rstrip(":"); continue
            if "m_SourcePrefab" in l:
                m=rx_src.search(l)
                if m: src[m.group(1)]+=1
            elif "m_Mesh: {fileID" in l:
                m=rx_mesh.search(l)
                if m:
                    k=m.group(2)+":"+m.group(1)
                    (col if tipo=="MeshCollider" else mf).add(k) if tipo in ("MeshCollider","MeshFilter") else None
            elif "propertyPath: m_Mesh" in l: prop="m_Mesh"
            elif prop and "objectReference:" in l:
                m=rx_mod.search(l)
                if m: mods.add(m.group(2)+":"+m.group(1))
                prop=None
    cache[path]=(src,col,mf,mods); return cache[path]
usadas=set(); colis=set(); vistos=set(); glbInst=collections.Counter()
def expandir(path,prof=0):
    src,col,mf,mods=varrer(path)
    usadas.update(mf); usadas.update(mods); colis.update(col)
    for g,n in src.items():
        glbInst[g]+=n
        if g in vistos: continue
        vistos.add(g)
        p=guid2path.get(g)
        if p is None: continue
        if p.endswith((".glb",".gltf")): usadas.update(porGuid.get(g,[]))
        elif p.endswith(".prefab") and prof<8: expandir(p,prof+1)
expandir("Assets/PipaVerse/Cenas/ReeloCity.unity")
MB=1048576
u=[k for k in usadas if k in cand]; c=[k for k in u if k in colis]
print("candidatas usadas pela cena (MeshFilter, inclusive dentro de prefabs/glb):",len(u),round(sum(cand[k][0] for k in u)/MB,1),"MB")
print("  destas com MeshCollider (puladas hoje):",len(c),round(sum(cand[k][0] for k in c)/MB,1),"MB")
print("  ganho do WebGlbNaoLegivel como está:",round(sum(cand[k][0] for k in u if k not in colis)/MB,1),"MB")
print("candidatas não alcançadas pela cena:",round(sum(v[0] for k,v in cand.items() if k not in usadas)/MB,1),"MB")
g=collections.Counter()
for k in u: g[cand[k][1].split("/")[3] if cand[k][1].count("/")>3 else cand[k][1]]+=cand[k][0]/MB
print({a:round(b,1) for a,b in g.most_common(10)})
json.dump({"usadas":u,"colisor":c},open("C:/Users/USURIO~2/AppData/Local/Temp/claude/D--Pipa-Verse-Pipa-Verse/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/y_alcance.json","w"))
