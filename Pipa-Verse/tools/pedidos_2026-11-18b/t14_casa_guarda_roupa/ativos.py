# m_IsActive de cada GameObject sob Interiores na cena fonte (só os desligados) — prefab instances não entram
import re, sys
cena=sys.argv[1]
go_nome={}; go_ativo={}; tr_go={}; tr_pai={}; cur=None; tipo=None
for linha in open(cena,encoding='utf-8',errors='replace'):
    if linha.startswith('--- !u!'):
        m=re.match(r'--- !u!(\d+) &(-?\d+)',linha); tipo=int(m.group(1)); cur=m.group(2); continue
    if tipo==1:
        if linha.startswith('  m_Name:'): go_nome[cur]=linha[9:].strip()
        elif linha.startswith('  m_IsActive:'): go_ativo[cur]=linha.split(':')[1].strip()
    elif tipo in (4,224):
        if linha.startswith('  m_GameObject:'): tr_go[cur]=re.search(r'fileID: (-?\d+)',linha).group(1)
        elif linha.startswith('  m_Father:'): tr_pai[cur]=re.search(r'fileID: (-?\d+)',linha).group(1)
def cam(t):
    p=[]
    while t and t!='0' and t in tr_go: p.append(go_nome.get(tr_go[t],'?')); t=tr_pai.get(t)
    return '/'.join(reversed(p))
for t,g in tr_go.items():
    c=cam(t)
    if c.startswith('Interiores') and go_ativo.get(g)=='0': print('DESLIGADO', c)
