import json, math
R=json.load(open('../../../PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json',encoding='utf-8'))
LP=json.load(open('../o12k/lp.json',encoding='utf-8'))
HL,HW=2.45,1.05
def tolocal(b,x,z):
    th=math.radians(b['yaw']); dx=x-b['p'][0]; dz=z-b['p'][2]
    # inverse of Unity yaw: local = R(-yaw) * d
    lx= dx*math.cos(th) + dz*math.sin(th); lz= -dx*math.sin(th) + dz*math.cos(th)
    return lx,lz
def pen(b,x,z,tx,tz):
    # max penetration of car rectangle corners into building col box (local)
    best=-9
    for sl in (-HL,0,HL):
        for sw in (-HW,HW):
            cx=x+tx*sl - tz*sw; cz=z+tz*sl + tx*sw
            lx,lz=tolocal(b,cx,cz)
            d=min(lx-b['col_min'][0], b['col_max'][0]-lx, lz-b['col_min'][2], b['col_max'][2]-lz)
            best=max(best,d)
    return best
out={}
for kind,lst in (('f',R['faixas']),('c',R['conexoes'])):
    for i,f in enumerate(lst):
        pts=f['pts']
        for k in range(len(pts)-1):
            ax,az=pts[k]; bx,bz=pts[k+1]; L=math.hypot(bx-ax,bz-az)
            if L<1e-3: continue
            tx,tz=(bx-ax)/L,(bz-az)/L
            n=max(1,int(L/0.5))
            for j in range(n+1):
                x=ax+(bx-ax)*j/n; z=az+(bz-az)*j/n
                for b in LP:
                    if abs(x-b['p'][0])>40 or abs(z-b['p'][2])>40: continue
                    p=pen(b,x,z,tx,tz)
                    if p>-0.0:
                        key=(kind, f.get('id', i) if kind=='f' else i, b['nome'])
                        if p>out.get(key,(-9,))[0]: out[key]=(p,round(x,2),round(z,2))
for k,v in sorted(out.items(), key=lambda kv:-kv[1][0]): print(k,v)
print(len(out))
