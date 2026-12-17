# O12J (15/11/2026): malha de colisão nova e leve, que segue a superfície original.
# 1) solda; 2) regiões quase planas (crescimento por arestas, todos os vértices a <= PLANO do plano ajustado);
# 3) cada região: une os triângulos em 2D no plano dela, simplifica o contorno (<= TOL) e triangula de novo (earcut);
# 4) modo "chão" (2,5D: ruas/calçadas): faces de cima viram regiões; as paredes (meio-fio, muro de arrimo) são refeitas a partir do
#    contorno de cima, só onde a original tinha parede, até o pé da parede original; o fundo que fica embaixo do chão sai.
import numpy as np, shapely, mapbox_earcut as earcut, time, triangle
from shapely.geometry import Polygon
from shapely import STRtree
from collections import defaultdict
from distancia import distancia

def soldar(v, t, eps):
    q = np.round(v / eps).astype(np.int64)
    _, ini, inv = np.unique(q, axis=0, return_index=True, return_inverse=True)
    inv = inv.ravel(); t2 = inv[t]
    ok = (t2[:,0]!=t2[:,1])&(t2[:,1]!=t2[:,2])&(t2[:,0]!=t2[:,2]); t2 = t2[ok]
    k = np.argmin(t2,axis=1); rot = np.stack([t2[np.arange(len(t2)),(k+i)%3] for i in range(3)],1)
    _, u = np.unique(rot, axis=0, return_index=True)
    return v[ini], t2[np.sort(u)]

def base(n):
    a = np.array([1.,0,0]) if abs(n[0])<0.9 else np.array([0,1.,0])
    u = np.cross(n,a); u/=np.linalg.norm(u); w=np.cross(n,u); return u,w

def vizinhos(t):
    """faces vizinhas por aresta (soldada)"""
    e = np.concatenate([t[:,[0,1]], t[:,[1,2]], t[:,[2,0]]]); f = np.tile(np.arange(len(t)),3)
    e = np.sort(e,axis=1); key = e[:,0].astype(np.int64)*(int(t.max())+1)+e[:,1]
    o = np.argsort(key,kind='stable'); key=key[o]; f=f[o]
    viz = [[] for _ in range(len(t))]
    i=0; N=len(key)
    br = np.flatnonzero(np.diff(key)!=0)+1; ini=np.concatenate([[0],br]); fim=np.concatenate([br,[N]])
    for a,b in zip(ini,fim):
        if b-a<2: continue
        fs=f[a:b]
        for x in fs:
            for y in fs:
                if x!=y: viz[x].append(y)
    return viz

def ajustar(P):
    c = P.mean(0); _,_,vt = np.linalg.svd(P-c, full_matrices=False); n = vt[2]; return c, n

def regioes(v, t, n, sel, plano, ang_cos):
    """crescimento de regiões quase planas sobre as faces 'sel'. Devolve lista de (faces, c, normal)."""
    idx = np.flatnonzero(sel); loc = -np.ones(len(t), int); loc[idx] = np.arange(len(idx))
    tt = t[idx]; viz = vizinhos(tt); nn = n[idx]
    p = v[tt]; ar = np.linalg.norm(np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]),axis=1)
    feito = np.zeros(len(idx), bool); out = []
    for s in np.argsort(-ar):
        if feito[s]: continue
        reg=[s]; feito[s]=True; c=p[s].mean(0); nr=nn[s]; fila=[s]; prox_refit=8; pts=[p[s]]
        while fila:
            f=fila.pop()
            for g in viz[f]:
                if feito[g]: continue
                if nn[g]@nr < ang_cos: continue
                if np.abs((p[g]-c)@nr).max() > plano: continue
                feito[g]=True; reg.append(g); fila.append(g); pts.append(p[g])
                if len(reg) >= prox_refit:
                    P=np.concatenate(pts); c2,n2=ajustar(P)
                    if n2@nr<0: n2=-n2
                    if np.abs((P-c2)@n2).max() <= plano: c,nr=c2,n2
                    prox_refit*=2
        P=np.concatenate(pts); c2,n2=ajustar(P)
        if n2@nr<0: n2=-n2
        if np.abs((P-c2)@n2).max() <= plano: c,nr=c2,n2
        out.append((idx[np.array(reg)], c, nr))
    return out

SEG_MAX = 4.0   # contorno dividido a cada <= 4 m antes da Delaunay restrita (GEOS): sem lascas compridas, que o PhysX/BVH tratam mal
def triangular(pg, rings, tol):
    pg2 = shapely.segmentize(pg, SEG_MAX*tol/0.008)
    gc = shapely.constrained_delaunay_triangles(pg2)
    tr = [np.asarray(g.exterior.coords)[:3] for g in getattr(gc,'geoms',[]) if not g.is_empty]
    if not tr: return None, None
    X = np.stack(tr)                                   # (n,3,2)
    flat = X.reshape(-1,2); q = np.round(flat/ (tol*1e-3)).astype(np.int64)
    _, ini, inv = np.unique(q, axis=0, return_index=True, return_inverse=True)
    return flat[ini], inv.reshape(-1,3)

def poligonos(v, t, faces, c, nr, tol):
    """une as faces da região no plano (c, nr), simplifica o contorno e devolve (V3, T, aneis3D)"""
    u,w = base(nr); P = v[t[faces]]-c; x=P@u; y=P@w
    tri2 = shapely.polygons(np.stack([np.stack([x[:,i],y[:,i]],-1) for i in range(3)],1))
    g = shapely.union_all(tri2, grid_size=tol*0.01)
    polys0 = [g] if isinstance(g,Polygon) else [q for q in getattr(g,'geoms',[]) if isinstance(q,Polygon)]
    polys = []
    for q in polys0:            # simplifica cada peça; faixa estreita que sumiria (ou mudaria > 10% da área) fica sem simplificar
        qs = q.simplify(tol, preserve_topology=True) if tol>0 else q
        ok = isinstance(qs,Polygon) and not qs.is_empty and qs.is_valid and abs(qs.area-q.area) <= 0.1*q.area
        polys.append(qs if ok else q)
    Vs=[]; Ts=[]; aneis=[]; nv=0
    for pg in polys:
        if pg.is_empty or pg.area < 1e-10: continue
        pg = shapely.geometry.polygon.orient(pg, 1.0)
        rings=[np.asarray(pg.exterior.coords)[:-1]]+[np.asarray(r.coords)[:-1] for r in pg.interiors]
        rings=[r for r in rings if len(r)>=3]
        if not rings: continue
        for r in rings: aneis.append(c + np.outer(r[:,0],u) + np.outer(r[:,1],w))
        # aba: a peça cresce TOL para fora (no próprio plano) e cobre a fresta que a simplificação abre junto da vizinha
        pgb = pg.buffer(tol, join_style='mitre', mitre_limit=2.0).simplify(tol*0.25)
        if isinstance(pgb, Polygon) and pgb.is_valid and not pgb.is_empty:
            pg = shapely.geometry.polygon.orient(pgb, 1.0)
            rings=[np.asarray(pg.exterior.coords)[:-1]]+[np.asarray(r.coords)[:-1] for r in pg.interiors]
        verts, tri = triangular(pg, rings, tol)
        if tri is None or len(tri)==0: continue
        V3 = c + np.outer(verts[:,0],u) + np.outer(verts[:,1],w)
        e=np.cross(V3[tri[:,1]]-V3[tri[:,0]], V3[tri[:,2]]-V3[tri[:,0]])@nr
        tri=np.where((e<0)[:,None], tri[:,[0,2,1]], tri)
        Vs.append(V3); Ts.append(tri)
    return Vs, Ts, aneis

def parede_poligono(a3, b3, a2, b2, Pf, uu, ww, up, tol, escala):
    """parede vertical sob a aresta a3-b3 até o pé das paredes originais (envoltória de baixo), em (s, altura)"""
    L=np.linalg.norm(b2-a2); d=(b2-a2)/L
    V=Pf.reshape(-1,3); s=(np.stack([V@uu,V@ww],-1)-a2)@d; h=V@up
    s=np.clip(s,0,L); ha=a3@up; hb=b3@up
    passo=max(tol*2, L/400)
    nb=int(np.ceil(L/passo))+1; b=np.minimum((s/passo).astype(int), nb-1)
    m=np.full(nb, np.inf); np.minimum.at(m, b, h)
    sb=np.minimum(np.arange(nb)*passo, L); ok=np.isfinite(m)
    if ok.sum()<1: return None
    sb=sb[ok]; m=m[ok]
    if sb[0]>0: sb=np.r_[0,sb]; m=np.r_[m[0],m]
    if sb[-1]<L: sb=np.r_[sb,L]; m=np.r_[m,m[-1]]
    topo=ha+(hb-ha)*sb/L; m=np.minimum(m, topo-0.002/escala)
    if (topo-m).max() < 0.004/escala: return None
    linha=shapely.LineString(np.stack([sb,m],-1)).simplify(tol)
    pb=np.asarray(linha.coords)
    pg=Polygon(np.concatenate([[[0,ha],[L,hb]], pb[::-1]]))
    if not pg.is_valid: pg=pg.buffer(0)
    if pg.is_empty: return None
    pgs=[pg] if isinstance(pg,Polygon) else list(pg.geoms)
    Qs=[]; Ts=[]; o=0
    for q in pgs:
        rings=[np.asarray(q.exterior.coords)[:-1]]
        vv,tt=triangular(q, rings, tol)
        if tt is None: continue
        Q=a3[None,:]*0 + np.outer(vv[:,0],0)  # placeholder
        hor=np.stack([a2+d*x for x in vv[:,0]])
        Q=np.outer(hor[:,0],uu)+np.outer(hor[:,1],ww)+np.outer(vv[:,1],up)
        Qs.append(Q); Ts.append(tt+o); o+=len(Q)
    if not Qs: return None
    return np.concatenate(Qs), np.concatenate(Ts)

def remesh(v, t, up=np.array([0,1.,0]), escala=1.0, modo='auto', TOL=0.006, PLANO=0.006):
    t0=time.time(); tol=TOL/escala; plano=PLANO/escala
    v, t = soldar(v.astype(np.float64), t, 0.0005/escala)
    p=v[t]; n=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); ar=np.linalg.norm(n,axis=1)
    ok=ar>1e-12; t=t[ok]; p=p[ok]; n=n[ok]/ar[ok,None]; ar=ar[ok]/2
    up=up/np.linalg.norm(up); nu=n@up; st={}
    # malha de FACE DUPLA (T14: cada face também ao contrário, para não atravessar por trás): trabalha num lado só e devolve o verso
    ks=np.sort(t,axis=1); kk=ks[:,0].astype(np.int64)*len(v)*len(v)+ks[:,1].astype(np.int64)*len(v)+ks[:,2]
    o_=np.argsort(kk,kind='stable'); kso=kk[o_]; gem=np.zeros(len(t),bool)
    iguais=np.flatnonzero(kso[1:]==kso[:-1]); gem[o_[iguais]]=True; gem[o_[iguais+1]]=True
    dupla = gem.mean() >= 0.3; st['dupla']=bool(dupla)
    v_orig, t_orig = v, t
    if dupla:
        # de cada par fica a face que olha para cima (ou a primeira)
        tira=np.zeros(len(t),bool)
        for a_,b_ in zip(o_[iguais], o_[iguais+1]):
            if tira[a_] or tira[b_]: continue
            tira[b_ if nu[a_]>=nu[b_] else a_]=True
        t=t[~tira]; p=p[~tira]; n=n[~tira]; ar=ar[~tira]; nu=nu[~tira]
    Vs=[]; Ts=[]; nv=[0]; st.update(triAntes=len(t_orig), triUmLado=len(t))
    def add(V,T):
        for a,b in zip(V,T): Vs.append(a); Ts.append(b+nv[0]); nv[0]+=len(a)
    usado=np.zeros(len(t),bool); bid=np.zeros(0,int); emb=np.zeros(0,bool)
    if modo in ('auto','chao'):
        top = nu > 0.2; parede = np.abs(nu) <= 0.2; baixo = nu < -0.2
        # 2,5D? em cada ponto do plano só um chão (sem andar em cima de andar): soma das áreas projetadas ≈ área da união
        a_proj = (ar[top]*nu[top]).sum()
        if a_proj > 0:
            uu,ww=base(up); P=v[t[top]]; X=np.stack([P@uu, P@ww],-1)
            un = shapely.union_all(shapely.polygons(X), grid_size=1e-4/escala).area
            st['sobreposto']=round(1-un/a_proj,4)
        else: st['sobreposto']=1
        chao = modo=='chao' or (st['sobreposto'] < 0.01 and a_proj > 0.3*(ar*np.abs(nu)).sum())
    else: chao=False
    st['modo']='chao' if chao else 'planos'
    if chao:
        regs = regioes(v,t,n,top,plano,np.cos(np.radians(20)))
        aneis_all=[]
        for faces,c,nr in regs:
            V,T,an = poligonos(v,t,faces,c,nr,tol); add(V,T); aneis_all+=an; usado[faces]=True
        st['regioes_cima']=len(regs)
        # paredes originais: segmento no plano horizontal + faixa de altura
        uu,ww=base(up); pid=np.flatnonzero(parede)
        if len(pid):
            P=v[t[pid]]; X=np.stack([P@uu,P@ww],-1); H=P@up
            # extremos do segmento: maior distância entre os 3 pontos projetados
            d01=np.linalg.norm(X[:,0]-X[:,1],axis=1); d12=np.linalg.norm(X[:,1]-X[:,2],axis=1); d20=np.linalg.norm(X[:,2]-X[:,0],axis=1)
            k=np.argmax(np.stack([d01,d12,d20],1),1); A=X[np.arange(len(pid)),k]; B=X[np.arange(len(pid)),(k+1)%3]
            segs=shapely.linestrings(np.stack([A,B],1)); arv=STRtree(segs)
            hmin=H.min(1); hmax=H.max(1)
            dist=tol+0.003/escala
            nparede=0
            for anel in aneis_all:
                m=len(anel)
                for i in range(m):
                    a3=anel[i]; b3=anel[(i+1)%m]
                    a2=np.array([a3@uu,a3@ww]); b2=np.array([b3@uu,b3@ww])
                    if np.linalg.norm(a2-b2) < 1e-6: continue
                    ab=shapely.linestrings([a2,b2])
                    cand=arv.query(ab, predicate='dwithin', distance=dist)
                    if len(cand)==0: continue
                    # a parede inteira (os 2 extremos) colada na aresta, e o topo da parede na altura da aresta
                    da=shapely.distance(shapely.points(A[cand]), ab); db=shapely.distance(shapely.points(B[cand]), ab)
                    htop=min(a3@up,b3@up)
                    okc=cand[(da<=dist)&(db<=dist)&(hmax[cand]>=htop-0.03/escala)]
                    if len(okc)==0: continue
                    usado[pid[okc[hmax[okc] <= htop + tol]]]=True      # parede que sobe acima da aresta fica também no "resto"
                    if hmin[okc].min() > htop-0.004/escala: continue
                    W=parede_poligono(a3, b3, a2, b2, P[okc], uu, ww, up, tol, escala)
                    if W is None: continue
                    Q,TQ=W; nm=(n[pid[okc]]*ar[pid[okc],None]).sum(0)
                    e=np.cross(Q[TQ[:,1]]-Q[TQ[:,0]],Q[TQ[:,2]]-Q[TQ[:,0]])@nm
                    TQ=np.where((e<0)[:,None],TQ[:,[0,2,1]],TQ)
                    add([Q],[TQ]); nparede+=1
            st['paredes']=nparede
        # fundo embaixo do chão (a até 1,5 m abaixo de uma face de cima): sai
        bid=np.flatnonzero(baixo)
        if len(bid):
            P=v[t[top]]; X=np.stack([P@uu,P@ww],-1); arvT=STRtree(shapely.polygons(X)); Htop=(P@up).max(1)
            cen=v[t[bid]].mean(1); cx=np.stack([cen@uu,cen@ww],-1); ch=cen@up
            ii,jj=arvT.query(shapely.points(cx), predicate='intersects')
            emb=np.zeros(len(bid),bool)
            okk=(Htop[jj]>=ch[ii]-1e-4)&(Htop[jj]-ch[ii]<=1.5/escala)
            emb[ii[okk]]=True
            usado[bid[emb]]=True; st['fundo_tirado']=int(emb.sum())
    # o que sobrou (paredes soltas, fundos expostos, tudo no modo planos): regiões quase planas em qualquer direção
    resto=~usado
    if resto.any():
        regs=regioes(v,t,n,resto,plano,np.cos(np.radians(10)))
        st['regioes_resto']=len(regs)
        for faces,c,nr in regs:
            if len(faces)<=2:
                uv,inv=np.unique(t[faces],return_inverse=True); add([v[uv]],[inv.reshape(-1,3)]); continue
            V,T,_=poligonos(v,t,faces,c,nr,tol); add(V,T)
    V=np.concatenate(Vs) if Vs else np.zeros((0,3)); T=np.concatenate(Ts) if Ts else np.zeros((0,3),int)
    V,T=soldar(V,T,0.0005/escala)
    # LIMPEZA: triângulo novo com algum ponto a mais de 1,8 cm da original (parede que desceu demais etc.) sai
    q=V[T]; cq=q.mean(1); Pn=[cq]+[q[:,k]+(cq-q[:,k])*0.02 for k in range(3)]
    an=np.linalg.norm(np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]),axis=1)/2
    rngn=np.random.default_rng(3); nk=np.minimum((an*400.0*escala*escala).astype(int),200); rep=np.repeat(np.arange(len(T)),nk)
    if len(rep):
        r1=np.sqrt(rngn.random(len(rep))); r2=rngn.random(len(rep)); qq=q[rep]
        Pn.append(qq[:,0]*(1-r1)[:,None]+qq[:,1]*(r1*(1-r2))[:,None]+qq[:,2]*(r1*r2)[:,None])
    Tid=np.concatenate([np.arange(len(T))]*4+[rep])
    dn=distancia(np.concatenate(Pn), v, t, 0.05/escala)
    longe=np.unique(Tid[dn>0.018/escala]); st['limpeza_tri']=len(longe)
    if len(longe): T=np.delete(T,longe,axis=0)
    # REMENDO (garantia): face exposta da original que ficou a mais de ERR da nova entra como era (os triângulos originais)
    expo=np.ones(len(t),bool)
    if chao and len(bid): expo[bid[emb]]=False
    fid=np.flatnonzero(expo); Pq=[]; Fq=[]
    pp=p[fid]; cc=pp.mean(1)
    for wv in (None,0,1,2):
        Pq.append(cc if wv is None else pp[:,wv]+(cc-pp[:,wv])*0.02); Fq.append(fid)
    rng=np.random.default_rng(7); dens=400.0*escala*escala
    nk=np.minimum((ar[fid]*dens).astype(int),200); rep=np.repeat(np.arange(len(fid)),nk)
    if len(rep):
        r1=np.sqrt(rng.random(len(rep))); r2=rng.random(len(rep)); q=pp[rep]
        Pq.append(q[:,0]*(1-r1)[:,None]+q[:,1]*(r1*(1-r2))[:,None]+q[:,2]*(r1*r2)[:,None]); Fq.append(fid[rep])
    Pq=np.concatenate(Pq); Fq=np.concatenate(Fq)
    ERR=0.015/escala
    d=distancia(Pq, V, T, 0.05/escala)
    ruins=np.unique(Fq[d>ERR]); st['remendo_faces']=len(ruins)
    if len(ruins):
        uv,inv=np.unique(t[ruins],return_inverse=True)
        T=np.concatenate([T, inv.reshape(-1,3)+len(V)]); V=np.concatenate([V, v[uv]])
        V,T=soldar(V,T,0.0005/escala)
    if dupla:
        T=np.concatenate([T, T[:,[0,2,1]]]); V,T=soldar(V,T,0.0005/escala)
    st['triDepois']=len(T); st['seg']=round(time.time()-t0,1)
    return V.astype(np.float32),T.astype(np.int32),st

if __name__=='__main__':
    import sys
    from ler import ler
    for f in sys.argv[1:]:
        v,t=ler(f); V,T,st=remesh(v,t)
        print(f.split('/')[-1], st)
        np.savez(f.split('/')[-1]+'.npz', V=V, T=T)
