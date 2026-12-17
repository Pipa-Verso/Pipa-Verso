# t10: lê a cena ReeloCity do disco (só leitura) e lista filhos de Bairro_Praca com materiais
import re, sys, os, glob
P="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
txt=open(P,encoding='utf-8',errors='replace').read()
blocos={}
for m in re.finditer(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)',txt,re.S):
    blocos[m.group(2)]=(m.group(1),m.group(3))
del txt
# guid->path
g2p={}
for meta in glob.glob("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/**/*.mat.meta",recursive=True):
    g=re.search(r'guid: (\w+)',open(meta,encoding='utf-8',errors='replace').read()).group(1); g2p[g]=meta[:-5].split('Assets/')[-1] if 'Assets/' in meta else meta
nome={}; tr_go={}; go_tr={}; filhos={}
for fid,(t,b) in blocos.items():
    if t=='1':
        n=re.search(r'm_Name: (.*)',b); nome[fid]=n.group(1) if n else '?'
    if t=='4':
        mm=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',b)
        if not mm: continue
        g=mm.group(1); tr_go[fid]=g; go_tr[g]=fid
        filhos[fid]=re.findall(r'- \{fileID: (-?\d+)\}',b.split('m_Children:')[1].split('m_Father')[0]) if 'm_Children:' in b else []
def mats(go):
    b=blocos[go][1]; out=[]
    for c in re.findall(r'component: \{fileID: (-?\d+)\}',b):
        t,cb=blocos.get(c,('',''))
        if t=='23':
            out+= [g2p.get(g,g) for g in re.findall(r'guid: (\w+)',cb.split('m_Materials:')[1].split('m_StaticBatchInfo')[0])]
    return out
alvo=sys.argv[1] if len(sys.argv)>1 else 'Bairro_Praca'
raiz=[g for g,n in nome.items() if n==alvo]
def walk(tr,d):
    go=tr_go.get(tr)
    if go is None or go not in blocos: print('  '*d+'(prefab)',tr); return
    m=mats(go)
    pos=re.search(r'm_LocalPosition: \{x: ([^,]*), y: ([^,]*), z: ([^}]*)\}',blocos[tr][1]).groups()
    print('  '*d+nome.get(go,'?'), [x.split('/')[-1] for x in m], pos)
    if d<int(sys.argv[2] if len(sys.argv)>2 else 1):
        for f in filhos.get(tr,[]): walk(f,d+1)
for r in raiz: walk(go_tr[r],0)
