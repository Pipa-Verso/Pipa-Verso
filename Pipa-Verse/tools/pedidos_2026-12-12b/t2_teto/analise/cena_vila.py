# Le da cena (disco) todos os filhos de Vila_Casas: nome, ativo, malha (guid,fid), posicao local, renderer ligado
import re, sys, mmap, json
f=open(sys.argv[1],'rb'); mm=mmap.mmap(f.fileno(),0,access=mmap.ACCESS_READ)
txt=mm[:].decode('utf-8',errors='replace')
blocos={}
for m in re.finditer(r"--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)", txt, re.S):
    blocos[m.group(2)]=(m.group(1),m.group(3))
pai=sys.argv[2]
tr=blocos[pai][1]
filhos=re.findall(r"- \{fileID: (-?\d+)\}", tr.split('m_Children:')[1].split('m_Father')[0])
res=[]
def go_de(tid):
    return re.search(r"m_GameObject: \{fileID: (-?\d+)\}", blocos[tid][1]).group(1)
for t in filhos:
    tt=blocos[t][1]
    g=go_de(t); gb=blocos[g][1]
    nome=re.search(r"m_Name: (.*)",gb).group(1).strip(); ativo=re.search(r"m_IsActive: (\d)",gb).group(1)
    pos=re.search(r"m_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}",tt).groups()
    rot=re.search(r"m_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}",tt).groups()
    sc=re.search(r"m_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}",tt).groups()
    comps=re.findall(r"component: \{fileID: (-?\d+)\}",gb)
    mesh=None; ren=None; col=None; nsub=0
    for c in comps:
        tp,b=blocos.get(c,(None,''))
        if tp=='33': mesh=re.search(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+)",b); mesh=mesh.groups() if mesh else None
        if tp=='23': ren=re.search(r"m_Enabled: (\d)",b).group(1); mats=re.findall(r"- \{fileID: 2100000, guid: (\w+)",b)
        if tp=='64': cm=re.search(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+)",b); col=cm.groups() if cm else None
    res.append(dict(nome=nome,ativo=ativo,pos=pos,rot=rot,esc=sc,mesh=mesh,ren=ren,col=col,mats=mats if ren else None))
json.dump(res,open(sys.argv[3],'w'),indent=0)
print(len(res))
