# t25 (12/11): "prédio mostrando por dentro" medido no .glb: raios horizontais de fora para dentro, nas 4 faces, grade de 1 m.
# Para cada raio, o 1º triângulo atingido: frente (ok), costas sem doubleSided (VAZA: a face some e vê-se o interior) ou nada
# (BURACO: atravessa). Só leitura. Uso: python glb_vazado.py arquivos.glb
import sys, os, numpy as np
sys.path.insert(0, os.path.dirname(__file__))
from glb_normais import ler, acc
def quat(q):
    x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def mat(n):
    if 'matrix' in n: return np.array(n['matrix']).reshape(4,4).T
    M=np.eye(4); M[:3,:3]=quat(n.get('rotation',[0,0,0,1]))@np.diag(n.get('scale',[1,1,1])); M[:3,3]=n.get('translation',[0,0,0]); return M
def tris(p):
    g,b=ler(p); mats=g.get('materials',[]); T=[]; DS=[]
    def rec(i,P):
        n=g['nodes'][i]; M=P@mat(n)
        if 'mesh' in n:
            for pr in g['meshes'][n['mesh']]['primitives']:
                if pr.get('mode',4)!=4 or 'indices' not in pr: continue
                V=acc(g,b,pr['attributes']['POSITION']).astype(np.float64); V=V@M[:3,:3].T+M[:3,3]
                I=acc(g,b,pr['indices']).astype(np.int64).reshape(-1,3)
                if np.linalg.det(M[:3,:3])<0: I=I[:,[0,2,1]]
                mt=pr.get('material'); ds=mats[mt].get('doubleSided',False) if mt is not None else False
                am=mats[mt].get('alphaMode','OPAQUE') if mt is not None else 'OPAQUE'
                T.append(V[I]); DS.append(np.full(len(I), 2 if am=='BLEND' else (1 if ds else 0)))
        for c in n.get('children',[]): rec(c,M)
    for r in g['scenes'][g.get('scene',0)]['nodes']: rec(r,np.eye(4))
    return np.concatenate(T), np.concatenate(DS)
def raios(T, DS, O, D):
    v0,e1,e2=T[:,0],T[:,1]-T[:,0],T[:,2]-T[:,0]; nf=np.cross(e1,e2); res=[]
    for o in O:
        h=np.cross(D,e2); a=np.einsum('ij,ij->i',e1,h); ok=np.abs(a)>1e-12; f=np.zeros_like(a); f[ok]=1/a[ok]
        s=o-v0; u=f*np.einsum('ij,ij->i',s,h); q=np.cross(s,e1); v=f*(q@D); t=f*np.einsum('ij,ij->i',e2,q)
        m=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>1e-4)
        idx=np.where(m)[0]
        idx=idx[DS[idx]!=2]  # vidro transparente não conta como parede
        if len(idx)==0: res.append('furo'); continue
        k=idx[np.argmin(t[idx])]; frente=nf[k]@D<0
        res.append('ok' if frente else ('dentro' if DS[k]==1 else 'vaza'))
    return res
if __name__=='__main__':
    for p in sys.argv[1:]:
        T,DS=tris(p); mn,mx=T.reshape(-1,3).min(0),T.reshape(-1,3).max(0)
        # glTF: Y para cima. 4 faces: -X,+X,-Z,+Z ; grade 1 m, de 0,5 m até o topo, margem 1 m das quinas
        out=[]
        for eixo,sinal,nome in ((0,1,'oeste(-X)'),(0,-1,'leste(+X)'),(2,1,'-Z'),(2,-1,'+Z')):
            outro=2 if eixo==0 else 0
            ys=np.arange(mn[1]+0.5,mx[1]-0.5,1.0); ws=np.arange(mn[outro]+1,mx[outro]-1,1.0)
            O=[]; D=np.zeros(3); D[eixo]=sinal
            for y in ys:
                for w in ws:
                    o=np.zeros(3); o[1]=y; o[outro]=w; o[eixo]=(mn[eixo]-1) if sinal>0 else (mx[eixo]+1); O.append(o)
            r=raios(T,DS,np.array(O),D); n=len(r)
            # por andar: térreo (até 4 m) x acima
            ry=np.repeat(ys,len(ws))
            vt=sum(1 for x,yy in zip(r,ry) if x=='vaza' and yy<mn[1]+4); va=sum(1 for x,yy in zip(r,ry) if x=='vaza' and yy>=mn[1]+4)
            ft=sum(1 for x,yy in zip(r,ry) if x=='furo' and yy<mn[1]+4); fa=sum(1 for x,yy in zip(r,ry) if x=='furo' and yy>=mn[1]+4)
            dt=sum(1 for x,yy in zip(r,ry) if x=='dentro' and yy<mn[1]+4); da=sum(1 for x,yy in zip(r,ry) if x=='dentro' and yy>=mn[1]+4)
            out.append(f"{nome}: n={n} vaza={vt}+{va} dentro={dt}+{da} furo={ft}+{fa}")
        print(os.path.basename(p), f"tam={np.round(mx-mn,1)}", " | ".join(out), flush=True)
