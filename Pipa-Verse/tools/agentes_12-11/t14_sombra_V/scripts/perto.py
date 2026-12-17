import pickle, sys, math, re
gos, trs, comp_go, mf, mr = pickle.load(open('idx.pkl','rb'))
go_tr = {t['go']: tid for tid, t in trs.items() if 'go' in t}
def qmul(a,b):
    x1,y1,z1,w1=a; x2,y2,z2,w2=b
    return [w1*x2+x1*w2+y1*z2-z1*y2, w1*y2-x1*z2+y1*w2+z1*x2, w1*z2+x1*y2-y1*x2+z1*w2, w1*w2-x1*x2-y1*y2-z1*z2]
def qrot(q,v):
    x,y,z,w=q; vx,vy,vz=v
    # v' = q v q*
    ix= w*vx+y*vz-z*vy; iy= w*vy+z*vx-x*vz; iz= w*vz+x*vy-y*vx; iw=-x*vx-y*vy-z*vz
    return [ix*w+iw*-x+iy*-z-iz*-y, iy*w+iw*-y+iz*-x-ix*-z, iz*w+iw*-z+ix*-y-iy*-x]
memo={}
def mundo(tid):
    if tid in memo: return memo[tid]
    t=trs.get(tid)
    if t is None: return ([0,0,0],[0,0,0,1],[1,1,1],'?')
    p=t.get('p',[0,0,0]); r=t.get('r',[0,0,0,1]); s=t.get('s',[1,1,1])
    pai=t.get('pai','0')
    if pai!='0' and pai in trs:
        pp,pr,ps,path=mundo(pai)
        sp=[p[0]*ps[0],p[1]*ps[1],p[2]*ps[2]]; rp=qrot(pr,sp)
        res=([pp[0]+rp[0],pp[1]+rp[1],pp[2]+rp[2]], qmul(pr,r), [ps[0]*s[0],ps[1]*s[1],ps[2]*s[2]], path+'/'+gos.get(t['go'],{}).get('name','?'))
    else: res=(p,r,s,gos.get(t.get('go'),{}).get('name','?'))
    memo[tid]=res; return res
alvo=sys.argv[1]; raio=float(sys.argv[2])
centros=[]
for gid,g in gos.items():
    if re.match(alvo, g.get('name','')) and gid in go_tr: centros.append(mundo(go_tr[gid]))
print('alvos',len(centros))
for c in centros[:3]: print(' ',c[3],[round(x,1) for x in c[0]])
# componentes por GO
gcomp={}
for cid,(k,g) in comp_go.items(): gcomp.setdefault(g,[]).append((k,cid))
saida={}
for gid,g in gos.items():
    if gid not in go_tr: continue
    w=mundo(go_tr[gid]); p=w[0]
    for c in centros:
        dx=p[0]-c[0][0]; dz=p[2]-c[0][2]
        if dx*dx+dz*dz<raio*raio:
            ms=[mf[cid].get('mesh','') for k,cid in gcomp.get(gid,[]) if k==33]
            rs=[(mr[cid].get('cast'),mr[cid].get('en')) for k,cid in gcomp.get(gid,[]) if k==23]
            if ms or rs:
                saida[gid]=f"{w[3]} act={g.get('act')} p={[round(x,2) for x in p]} s={[round(x,2) for x in w[2]]} d={math.hypot(dx,dz):.1f} mesh={ms[0][:60] if ms else '-'} rend={rs}"
            break
for v in sorted(saida.values()): print(v)
