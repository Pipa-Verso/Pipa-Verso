# P02 (23/11): varre a ReeloCity.unity (disco, sem abrir o Unity) e lista pistas/quadras/campos com malha, posição e materiais.
import re,glob,os,sys
os.chdir('D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse')
gm={}
for p in glob.glob('**/*.mat.meta',recursive=True):
    try: gm[re.search(r'guid: (\w+)',open(p,encoding='utf-8').read()).group(1)]=p[:-9]
    except Exception: pass
t=open('Cenas/ReeloCity.unity',encoding='utf-8',errors='replace').read()
byid={}
for d in re.split(r'\n--- ',t):
    m=re.match(r'!u!(\d+) &(-?\d+)',d)
    if m: byid[m.group(2)]=(m.group(1),d)
go={f:d for f,(c,d) in byid.items() if c=='1'}
tr={}
for f,(c,d) in byid.items():
    if c in('4','224'):
        g=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',d); fa=re.search(r'm_Father: \{fileID: (-?\d+)\}',d)
        p=re.search(r'm_LocalPosition: \{x: (\S+), y: (\S+), z: (\S+)\}',d)
        if g and fa and p: tr[f]=(g.group(1),fa.group(1),[float(v) for v in p.groups()])
def nome(g):
    m=re.search(r'm_Name: (.*)',go.get(g,'')); return m.group(1) if m else '?'
def cam(f):
    s=[]; x=y=z=0
    while f in tr:
        g,fa,p=tr[f]; s.append(nome(g)); x+=p[0];y+=p[1];z+=p[2]; f=fa
    return '/'.join(reversed(s)),(round(x,1),round(y,2),round(z,1))
pat=re.compile(sys.argv[1] if len(sys.argv)>1 else r'pista|skate|quadra|bowl|campo|campinho|esport|halfpipe|funbox|basquete|futsal|volei',re.I)
for f,(g,fa,p) in tr.items():
    c,w=cam(f)
    if pat.search(c):
        mats=[];mesh=None
        for cc in re.findall(r'component: \{fileID: (-?\d+)\}',go.get(g,'')):
            k,dd=byid.get(cc,('',''))
            if k in('23','137'): mats=[os.path.basename(gm.get(x,x[:8])) for x in re.findall(r'guid: (\w+), type: 2',dd)]
            if k=='33': mesh=re.search(r'm_Mesh: \{fileID: (-?\d+)(?:, guid: (\w+))?',dd).groups()
        if mats: print(c,w,'| mesh',mesh,'|',mats)
