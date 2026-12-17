# distância exata ponto → malha (só até um limite), com grade uniforme de triângulos. numpy puro.
import numpy as np

def _pt_tri(P, A, B, C):
    """distância de P[i] ao triângulo (A[i],B[i],C[i]) — Ericson, Real-Time Collision Detection 5.1.5, vetorizado"""
    ab=B-A; ac=C-A; ap=P-A
    d1=(ab*ap).sum(1); d2=(ac*ap).sum(1)
    bp=P-B; d3=(ab*bp).sum(1); d4=(ac*bp).sum(1)
    cp=P-C; d5=(ab*cp).sum(1); d6=(ac*cp).sum(1)
    vc=d1*d4-d3*d2; vb=d5*d2-d1*d6; va=d3*d6-d5*d4
    den=va+vb+vc; den=np.where(np.abs(den)<1e-30,1e-30,den)
    v=vb/den; w=vc/den; Q=A+ab*v[:,None]+ac*w[:,None]          # interior
    # regiões de vértice/aresta
    m=(d1<=0)&(d2<=0); Q[m]=A[m]
    m2=(d3>=0)&(d4<=d3); Q[m2]=B[m2]
    m3=(d6>=0)&(d5<=d6); Q[m3]=C[m3]
    mab=(vc<=0)&(d1>=0)&(d3<=0)&~m&~m2; t=d1/np.where(np.abs(d1-d3)<1e-30,1e-30,d1-d3); Q[mab]=(A+ab*t[:,None])[mab]
    mac=(vb<=0)&(d2>=0)&(d6<=0)&~m&~m3; t=d2/np.where(np.abs(d2-d6)<1e-30,1e-30,d2-d6); Q[mac]=(A+ac*t[:,None])[mac]
    mbc=(va<=0)&((d4-d3)>=0)&((d5-d6)>=0)&~m2&~m3; t=(d4-d3)/np.where(np.abs((d4-d3)+(d5-d6))<1e-30,1e-30,(d4-d3)+(d5-d6)); Q[mbc]=(B+(C-B)*t[:,None])[mbc]
    return np.linalg.norm(P-Q,axis=1)

def distancia(P, V, T, limite, cel=None):
    P=np.asarray(P,float)
    if len(P)>50000:
        return np.concatenate([_dist(P[i:i+50000],V,T,limite,cel) for i in range(0,len(P),50000)])
    return _dist(P,V,T,limite,cel)

def _dist(P, V, T, limite, cel=None):
    """min(distância de cada ponto P à malha (V,T), limite)"""
    P=np.asarray(P,float); V=np.asarray(V,float); T=np.asarray(T)
    out=np.full(len(P), limite, float)
    if len(T)==0 or len(P)==0: return out
    tri=V[T]; lo=tri.min(1)-limite; hi=tri.max(1)+limite
    ext=(V.max(0)-V.min(0)).max()
    if cel is None:
        el=np.median(np.linalg.norm(tri[:,1]-tri[:,0],axis=1))
        cel=max(ext/400, 2*limite, 1e-6)
    o=V.min(0)-limite
    ilo=np.floor((lo-o)/cel).astype(np.int64); ihi=np.floor((hi-o)/cel).astype(np.int64)
    n=np.maximum(ihi.max(0)+1,1)
    # células dos triângulos (triângulo grande demais: entra em várias células; limita para não explodir)
    cnt=np.prod(ihi-ilo+1,axis=1)
    rows=[]; cells=[]
    for i in np.flatnonzero(cnt>0):
        a=ilo[i]; b=ihi[i]
        if cnt[i]==1: rows.append(np.array([i])); cells.append(np.array([(a[0]*n[1]+a[1])*n[2]+a[2]])); continue
        xs,ys,zs=np.meshgrid(np.arange(a[0],b[0]+1),np.arange(a[1],b[1]+1),np.arange(a[2],b[2]+1),indexing='ij')
        c=((xs*n[1]+ys)*n[2]+zs).ravel(); cells.append(c); rows.append(np.full(len(c),i))
    cells=np.concatenate(cells); rows=np.concatenate(rows)
    ordc=np.argsort(cells,kind='stable'); cells=cells[ordc]; rows=rows[ordc]
    ip=np.floor((P-o)/cel).astype(np.int64)
    dentro=np.all((ip>=0)&(ip<n),axis=1)
    pc=np.where(dentro,(ip[:,0]*n[1]+ip[:,1])*n[2]+ip[:,2],-1)
    a=np.searchsorted(cells,pc,'left'); b=np.searchsorted(cells,pc,'right'); b=np.where(dentro,b,a)
    k=b-a; tot=k.sum()
    if tot==0: return out
    CH=4_000_000
    pid=np.repeat(np.arange(len(P)),k)
    off=np.arange(tot)-np.repeat(np.cumsum(k)-k,k)
    tid=rows[np.repeat(a,k)+off]
    for s in range(0,tot,CH):
        pi=pid[s:s+CH]; ti=tid[s:s+CH]
        d=_pt_tri(P[pi],tri[ti,0],tri[ti,1],tri[ti,2])
        np.minimum.at(out,pi,d)
    return out
