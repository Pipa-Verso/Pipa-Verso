# Extrai do RE_Rabiolas.glb (rabiolas presas nos fios, aprovadas 19/10) o caminho da linha de cada rabiola (cada tubo = 1 cadeia)
# e as cores das sacolinhas. Saída no referencial LOCAL do nó no Unity (glTFast: x -> -x).
import json, struct, sys
import numpy as np
f, saida = sys.argv[1], sys.argv[2]
d=open(f,'rb').read()
L=struct.unpack('<I',d[12:16])[0]; js=json.loads(d[20:20+L]); bo=20+L; bl=struct.unpack('<I',d[bo:bo+4])[0]; B=d[bo+8:bo+8+bl]
def acc(i):
    a=js['accessors'][i]; bv=js['bufferViews'][a['bufferView']]; o=bv.get('byteOffset',0)+a.get('byteOffset',0)
    n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]; dt={5126:np.float32,5125:np.uint32,5123:np.uint16,5121:np.uint8}[a['componentType']]
    r=np.frombuffer(B,dtype=dt,count=a['count']*n,offset=o); return r.reshape(-1,n) if n>1 else r
CORES = [(0.80, 0.05, 0.05), (0.95, 0.80, 0.05), (0.05, 0.25, 0.80), (0.10, 0.55, 0.15), (0.92, 0.92, 0.90), (0.03, 0.03, 0.03),
         (0.95, 0.40, 0.03), (0.90, 0.30, 0.55), (0.45, 0.12, 0.55), (0.30, 0.70, 0.90)]   # gerar_enfeites.py (Sacolinha_k)
mats=[m['name'] for m in js['materials']]
itens=[]
for node in js['nodes']:
    if 'mesh' not in node: continue
    assert 'translation' not in node and 'rotation' not in node and 'scale' not in node and 'matrix' not in node, node
    me=js['meshes'][node['mesh']]; cores=[]; P=None; T=None
    for pr in me['primitives']:
        nm=mats[pr['material']]
        if nm=='Linha_Pipa': P=acc(pr['attributes']['POSITION']).astype(float); T=acc(pr['indices']).astype(int).reshape(-1,3)
        elif nm.startswith('Sacolinha_'): cores.append((int(nm.split('_')[1]), js['accessors'][pr['attributes']['POSITION']]['count']))
    cores=[CORES[k] for k,_ in sorted(cores,key=lambda x:-x[1])]
    # componentes do tubo da linha (vértices iguais em posição contam como um só)
    chave={}; idv=np.zeros(len(P),int)
    for i,p in enumerate(P): idv[i]=chave.setdefault(tuple(np.round(p,5)),len(chave))
    par=list(range(len(chave)))
    def r(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    for t in T:
        a,b,c=idv[t]; par[r(b)]=r(a); par[r(c)]=r(a)
    comp={}
    for i in range(len(P)): comp.setdefault(r(idv[i]),[]).append(i)
    cadeias=[]
    for vs in comp.values():
        Q=np.unique(np.round(P[vs],5),axis=0)
        # anéis do tubo (raio 1,5 mm, pontos a >= 5 cm): junta vértices a menos de 6 mm
        livre=np.ones(len(Q),bool); aneis=[]
        for i in range(len(Q)):
            if not livre[i]: continue
            dd=np.linalg.norm(Q-Q[i],axis=1); m=(dd<0.006)&livre; livre[m]=False; aneis.append(Q[m].mean(0))
        A=np.array(aneis)
        if len(A)<2: continue
        # ordena: começa no anel mais alto (y do glTF = cima) e vai sempre ao mais perto
        ordem=[int(np.argmax(A[:,1]))]; usado={ordem[0]}
        while len(ordem)<len(A):
            dd=np.linalg.norm(A-A[ordem[-1]],axis=1); dd[list(usado)]=1e9; j=int(np.argmin(dd)); ordem.append(j); usado.add(j)
        C=A[ordem]; C[:,0]*=-1   # glTF -> Unity (glTFast inverte x)
        comp_m=float(np.sum(np.linalg.norm(np.diff(C,axis=0),axis=1)))
        volta = (C[:,1].max()-C[:,1].min()) < 0.09   # a volta enrolada no fio (helice de 3,5 cm de raio)
        cadeias.append(dict(p=[round(float(x),4) for x in C.ravel()], volta=bool(volta), comp=round(comp_m,3)))
    cadeias.sort(key=lambda c:(c['volta'], -c['comp']))
    c1=cores[0] if cores else (0.92,0.92,0.9); c2=cores[1] if len(cores)>1 else c1
    itens.append(dict(nome=node['name'], cor=dict(r=c1[0],g=c1[1],b=c1[2],a=1.0), cor2=dict(r=c2[0],g=c2[1],b=c2[2],a=1.0), cadeias=cadeias))
    print(node['name'], 'cores',len(cores), 'cadeias',[(c['volta'],c['comp'],len(c['p'])//3) for c in cadeias])
json.dump(dict(itens=itens), open(saida,'w',encoding='utf-8'), ensure_ascii=False, separators=(',',':'))
