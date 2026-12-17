# Mede caixa (m, eixos Unity: X largura, Z fundo, Y altura) e triângulos de .glb — só leitura.
import json, struct, sys, glob, os
import numpy as np
def trs(n):
    if 'matrix' in n: return np.array(n['matrix']).reshape(4,4).T
    t=np.array(n.get('translation',[0,0,0])); r=n.get('rotation',[0,0,0,1]); s=np.array(n.get('scale',[1,1,1]))
    x,y,z,w=r
    R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    M=np.eye(4); M[:3,:3]=R*s; M[:3,3]=t; return M
def medir(p):
    with open(p,'rb') as f:
        f.read(12); L,_=struct.unpack('<II',f.read(8)); j=json.loads(f.read(L))
    acc=j['accessors']; meshes=j.get('meshes',[]); nodes=j.get('nodes',[])
    lo=np.full(3,1e9); hi=np.full(3,-1e9); tri=0
    def walk(i,P):
        nonlocal lo,hi,tri
        n=nodes[i]; M=P@trs(n)
        if 'mesh' in n:
            for pr in meshes[n['mesh']]['primitives']:
                a=acc[pr['attributes']['POSITION']]
                mn,mx=a['min'],a['max']
                for cx in (mn[0],mx[0]):
                    for cy in (mn[1],mx[1]):
                        for cz in (mn[2],mx[2]):
                            v=M@np.array([cx,cy,cz,1]); lo=np.minimum(lo,v[:3]); hi=np.maximum(hi,v[:3])
                if 'indices' in pr: tri+=acc[pr['indices']]['count']//3
                else: tri+=a['count']//3
        for c in n.get('children',[]): walk(c,M)
    sc=j['scenes'][j.get('scene',0)]
    for r in sc['nodes']: walk(r,np.eye(4))
    d=hi-lo
    return d, tri, len(j.get('materials',[]))
for pat in sys.argv[1:]:
    for p in sorted(glob.glob(pat)):
        try:
            d,t,m=medir(p)
            print(f"{os.path.basename(p)}\t{d[0]:.1f}\t{d[2]:.1f}\t{d[1]:.1f}\t{t}\t{m}")
        except Exception as e: print(os.path.basename(p),'ERRO',e)
