# t24 (12/11): lê os .glb dos prédios do Centro (só o JSON + min/max dos acessores) e acha peças chatas e largas na base (chão/rua/calçada).
import json, struct, sys, glob, os
import numpy as np
def quat(q):
    x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def mat(n):
    if 'matrix' in n: return np.array(n['matrix']).reshape(4,4).T
    M=np.eye(4); s=np.diag(n.get('scale',[1,1,1])); R=quat(n.get('rotation',[0,0,0,1])); M[:3,:3]=R@s; M[:3,3]=n.get('translation',[0,0,0]); return M
def ler(p):
    d=open(p,'rb').read(); l=struct.unpack('<I',d[12:16])[0]; return json.loads(d[20:20+l])
def caixas(g):
    out=[]
    def rec(i,P):
        n=g['nodes'][i]; M=P@mat(n)
        if 'mesh' in n:
            for pr in g['meshes'][n['mesh']]['primitives']:
                a=g['accessors'][pr['attributes']['POSITION']]; mn,mx=np.array(a['min']),np.array(a['max'])
                cs=np.array([[x,y,z,1] for x in (mn[0],mx[0]) for y in (mn[1],mx[1]) for z in (mn[2],mx[2])])@M.T
                out.append((n.get('name','?'),cs[:,:3].min(0),cs[:,:3].max(0),pr.get('material')))
        for c in n.get('children',[]): rec(c,M)
    for r in g['scenes'][g.get('scene',0)]['nodes']: rec(r,np.eye(4))
    return out
for p in sys.argv[1:]:
    g=ler(p); cx=caixas(g)
    if not cx: print(os.path.basename(p),'sem malha'); continue
    mn=np.min([c[1] for c in cx],0); mx=np.max([c[2] for c in cx],0); tam=mx-mn; area=tam[0]*tam[2]
    chatas=[c for c in cx if (c[2][1]-c[1][1])<1.5 and (c[2][0]-c[1][0])*(c[2][2]-c[1][2])>0.15*area and c[1][1]<mn[1]+1.0]
    mats=g.get('materials',[])
    print(f"{os.path.basename(p)} tam={tam.round(1)} n={len(cx)} chatas={len(chatas)}: "+" | ".join(f"{c[0]}[{mats[c[3]]['name'] if c[3] is not None else '-'}] y{c[1][1]:.2f}..{c[2][1]:.2f} {c[2][0]-c[1][0]:.0f}x{c[2][2]-c[1][2]:.0f}" for c in chatas[:6]))
