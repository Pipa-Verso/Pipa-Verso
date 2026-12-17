# Posição de mundo (composição dos Transforms do YAML) dos objetos pedidos numa cena .unity.
import re, sys
import numpy as np
def q2m(x,y,z,w):
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
cena=sys.argv[1]; nomes=set(sys.argv[2:])
go_nome={}; tr={}; cur=None; tipo=None
num=r'(-?[\d.eE+-]+)'
for linha in open(cena,encoding='utf-8',errors='replace'):
    if linha.startswith('--- !u!'):
        m=re.match(r'--- !u!(\d+) &(-?\d+)',linha); tipo=int(m.group(1)); cur=m.group(2)
        if tipo==4: tr[cur]={}
        continue
    if tipo==1 and linha.startswith('  m_Name:'): go_nome[cur]=linha[9:].strip()
    elif tipo==4:
        d=tr[cur]
        if linha.startswith('  m_GameObject:'): d['go']=re.search(r'fileID: (-?\d+)',linha).group(1)
        elif linha.startswith('  m_Father:'): d['pai']=re.search(r'fileID: (-?\d+)',linha).group(1)
        elif linha.startswith('  m_LocalPosition:'): d['p']=[float(v) for v in re.findall(r'[xyz]: '+num,linha)]
        elif linha.startswith('  m_LocalRotation:'): d['r']=[float(v) for v in re.findall(r'[xyzw]: '+num,linha)]
        elif linha.startswith('  m_LocalScale:'): d['s']=[float(v) for v in re.findall(r'[xyz]: '+num,linha)]
def mundo(t):
    d=tr.get(t)
    if d is None or 'p' not in d: return np.eye(4)
    M=np.eye(4); R=q2m(*d.get('r',[0,0,0,1])); M[:3,:3]=R*np.array(d.get('s',[1,1,1])); M[:3,3]=d['p']
    pai=d.get('pai','0')
    return (mundo(pai) if pai!='0' else np.eye(4))@M
for t,d in tr.items():
    n=go_nome.get(d.get('go'),'')
    if n in nomes:
        M=mundo(t); print(f"{n}: {M[:3,3].round(2).tolist()}")
