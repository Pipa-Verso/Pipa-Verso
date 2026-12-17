# lê triângulos de um nó/mesh do glb (posições em coordenadas do nó raiz) e resume por material
import sys, json, struct, numpy as np
exec(open(__import__('os').path.join(__import__('os').path.dirname(__file__),'glb_chao.py'),encoding='utf8').read().split('def caixas')[0])
CT={5120:np.int8,5121:np.uint8,5122:np.int16,5123:np.uint16,5125:np.uint32,5126:np.float32}
NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def abre(p):
    d=open(p,'rb').read(); l=struct.unpack('<I',d[12:16])[0]; g=json.loads(d[20:20+l]); o=20+l; bl=struct.unpack('<I',d[o:o+4])[0]; return g,d[o+8:o+8+bl]
def acc(g,b,i):
    a=g['accessors'][i]; bv=g['bufferViews'][a['bufferView']]; n=NC[a['type']]; t=CT[a['componentType']]
    off=bv.get('byteOffset',0)+a.get('byteOffset',0); st=bv.get('byteStride',0); sz=np.dtype(t).itemsize*n
    if st and st!=sz:
        raw=np.frombuffer(b,np.uint8,count=st*a['count'],offset=off).reshape(-1,st)[:,:sz].copy(); return raw.view(t).reshape(-1,n)
    return np.frombuffer(b,t,count=a['count']*n,offset=off).reshape(-1,n) if n>1 else np.frombuffer(b,t,count=a['count'],offset=off)
def tris_no(g,b,filtro):
    out=[]
    def rec(i,P):
        n=g['nodes'][i]; M=P@mat(n)
        if 'mesh' in n and filtro(n.get('name','')):
            for pr in g['meshes'][n['mesh']]['primitives']:
                v=acc(g,b,pr['attributes']['POSITION']).astype(float); v=(np.c_[v,np.ones(len(v))]@M.T)[:,:3]
                ix=acc(g,b,pr['indices']).reshape(-1,3) if 'indices' in pr else np.arange(len(v)).reshape(-1,3)
                out.append((n.get('name'),g['materials'][pr['material']]['name'] if 'material' in pr else '-',v[ix]))
        for c in n.get('children',[]): rec(c,M)
    for r in g['scenes'][0]['nodes']: rec(r,np.eye(4))
    return out
if __name__=='__main__':
    g,b=abre(sys.argv[1]); pref=sys.argv[2]
    for nome,mt,T in tris_no(g,b,lambda s:s.startswith(pref)):
        ymax=T[:,:,1].max(1); nrm=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); ar=np.linalg.norm(nrm,axis=1)/2; hz=np.abs(nrm[:,1])/(2*ar+1e-9)>0.9
        baixo=ymax<0.70
        print(f"{nome} [{mt}] tri={len(T)} area={ar.sum():.0f} baixos(y<0.70)={baixo.sum()} area_baixa={ar[baixo].sum():.0f} horiz_baixa={ar[baixo&hz].sum():.0f}")
