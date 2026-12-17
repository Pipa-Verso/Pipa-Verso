import re,glob,collections,os
D=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/Setores"
cab=re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?",re.M)
c=collections.Counter(); ex={}
for f in glob.glob(D+"/Perto_*.unity"):
    parts=cab.split(open(f,encoding='utf-8',errors='replace').read())
    gos={};tr={}
    for k in range(1,len(parts),4):
        t,i,b=parts[k],parts[k+1],parts[k+3]
        if t=="1": gos[i]=re.search(r"m_Name: (.*)",b).group(1).strip()
        elif t=="4":
            g=re.search(r"m_GameObject: \{fileID: (-?\d+)\}",b); p=re.search(r"m_Father: \{fileID: (-?\d+)\}",b)
            if g: tr[g.group(1)]=(i,p.group(1) if p else "0")
    t2g={v[0]:k for k,v in tr.items()}
    for go,n in gos.items():
        if not re.match(r"Poste",n): continue
        path=[];cur=go
        for _ in range(4):
            pai=tr.get(cur,(0,"0"))[1]
            if pai not in t2g: break
            cur=t2g[pai]; path.append(gos[cur])
        key=(re.sub(r"[\d.]+$","",n), " < ".join(re.sub(r"[\d.]+$","",x) for x in path[:3]))
        c[key]+=1; ex.setdefault(key,os.path.basename(f)+" "+n)
for k,v in c.most_common(): print(v,k,ex[k])
