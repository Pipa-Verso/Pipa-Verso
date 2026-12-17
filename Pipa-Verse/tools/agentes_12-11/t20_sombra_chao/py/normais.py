import re,struct,collections,sys,numpy as np
def malhas_normais(p, nomes=None):
    s=open(p,encoding='utf-8').read()
    partes=re.split(r"^--- !u!43 &(-?\d+)\n", s, flags=re.M); out={}
    for i in range(1,len(partes),2):
        b=partes[i+1]; nome=re.search(r"m_Name: (.*)",b).group(1).strip()
        if nomes and nome not in nomes: continue
        vd=b[b.index("m_VertexData:"):]
        nv=int(re.search(r"m_VertexCount: (\d+)", vd).group(1))
        ch=[tuple(int(x) for x in m.groups()) for m in re.finditer(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", vd)]
        stride=max(off+d*4 for st,off,f,d in ch if st==0 and d)
        data=bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", vd).group(1))
        V=np.array([struct.unpack_from('<3f',data,k*stride) for k in range(nv)]); N=np.array([struct.unpack_from('<3f',data,k*stride+12) for k in range(nv)])
        fmt=int(re.search(r"m_IndexFormat: (\d)", b).group(1)); ib=bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", b).group(1))
        subs=[tuple(int(x) for x in m.groups()) for m in re.finditer(r"firstByte: (\d+)\s+indexCount: (\d+)\s+topology: (\d+)\s+baseVertex: (\d+)", b)]
        T=[]
        for fb,ic,top,bv in subs:
            idx=np.array(struct.unpack_from("<%d%s"%(ic,"I" if fmt==1 else "H"),ib,fb))+bv; T.append(idx.reshape(-1,3))
        out[nome]=(V,N,T)
    return out
if __name__=='__main__':
    p=sys.argv[1]
    for nome,(V,N,T) in malhas_normais(p).items():
        for si,t in enumerate(T):
            g=np.cross(V[t[:,1]]-V[t[:,0]],V[t[:,2]]-V[t[:,0]]); l=np.linalg.norm(g,axis=1); g=g/np.maximum(l,1e-12)[:,None]
            # Unity: winding horario visto de frente; normal geometrica de frente = -cross (sistema canhoto) -> testar sinal vs normal de vertice
            nvm=N[t].mean(axis=1)
            deit=np.abs(g[:,1])>0.9
            if deit.sum()==0: continue
            print(nome,'sub',si,'tri deitados',deit.sum(),'geo y>0:',(g[deit,1]>0).sum(),'geo y<0:',(g[deit,1]<0).sum(),'| normal vertice y:',collections.Counter(np.round(nvm[deit,1],2)).most_common(4))
