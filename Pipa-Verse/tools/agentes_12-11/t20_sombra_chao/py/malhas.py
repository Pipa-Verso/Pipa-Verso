# t20: le malhas .asset (YAML Unity texto, varias por arquivo) -> {nome/fileID: (pos, tris)}
import re, struct
SZ={0:4,1:2,2:1,3:1,4:2,5:2,6:1,7:1,8:2,9:2,10:4,11:4}
def ler_bloco(s):
    subs=[tuple(int(x) for x in m.groups()) for m in re.finditer(r"firstByte: (\d+)\s+indexCount: (\d+)\s+topology: (\d+)\s+baseVertex: (\d+)", s)]
    fmt=int(re.search(r"m_IndexFormat: (\d)", s).group(1))
    ib=bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", s).group(1))
    vd=s[s.index("m_VertexData:"):]
    nv=int(re.search(r"m_VertexCount: (\d+)", vd).group(1))
    ch=[tuple(int(x) for x in m.groups()) for m in re.finditer(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", vd)]
    stride=0
    for st,off,f,d in ch:
        if st==0 and d: stride=max(stride, off+d*SZ.get(f,4))
    data=bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", vd).group(1))
    pos=[struct.unpack_from("<3f",data,i*stride) for i in range(nv)]
    c="I" if fmt==1 else "H"; tris=[]
    for fb,ic,top,bv in subs:
        idx=struct.unpack_from("<%d%s"%(ic,c),ib,fb); tris.append([(idx[k]+bv,idx[k+1]+bv,idx[k+2]+bv) for k in range(0,ic-2,3)])
    return pos,tris
def ler(p):
    s=open(p,encoding="utf-8",errors="replace").read()
    out={}
    partes=re.split(r"^--- !u!43 &(-?\d+)\n", s, flags=re.M)
    for i in range(1,len(partes),2):
        fid=partes[i]; b=partes[i+1]
        nome=re.search(r"m_Name: (.*)",b).group(1).strip()
        out[fid]=(nome,)+ler_bloco(b)
    return out
