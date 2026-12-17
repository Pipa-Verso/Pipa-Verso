# lista todos os postes (raiz) das cenas Perto e do núcleo, com posição (filho direto da raiz Perto_x_y => local = mundo)
import re,glob,os,json
D=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/Setores"
cab=re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?",re.M)
rx=re.compile(r"^(Poste(_rua|_praca|_alameda|_bosque|_contorno|_palco)?([._ ]\d+)*|Poste_RE_\d+|PosteEnergia_LN_\d+|Poste_Rua_.*)$")
out=[]
for f in glob.glob(D+"/Perto_*.unity"):
    parts=cab.split(open(f,encoding='utf-8',errors='replace').read()); gos={};tr={};comps={}
    for k in range(1,len(parts),4):
        t,i,b=parts[k],parts[k+1],parts[k+3]
        if t=="1": gos[i]=re.search(r"m_Name: (.*)",b).group(1).strip(); continue
        g=re.search(r"m_GameObject: \{fileID: (-?\d+)\}",b)
        if not g: continue
        comps.setdefault(g.group(1),[]).append(t)
        if t=="4":
            p=re.search(r"m_LocalPosition: \{x: (\S+), y: (\S+), z: (\S+)\}",b)
            fa=re.search(r"m_Father: \{fileID: (-?\d+)\}",b).group(1)
            tr[g.group(1)]=(i,fa,[float(x.rstrip(',')) for x in p.groups()])
    t2g={v[0]:k for k,v in tr.items()}
    for go,n in gos.items():
        if not rx.match(n): continue
        fa=tr[go][1]; pai=gos.get(t2g.get(fa,""),"")
        if not pai.startswith("Perto_"): continue
        out.append(dict(nome=n,cena=os.path.basename(f)[:-6],pos=[round(x,2) for x in tr[go][2]],comps=sorted(set(comps[go]))))
json.dump(out,open("postes_setores.json","w"),indent=0)
import collections
print(len(out), collections.Counter(re.sub(r"[\d.]+$","",o["nome"]) for o in out))
