import numpy as np
from collections import defaultdict
CEL = 2.0
def grade(T):
    g = defaultdict(list)
    mn = np.floor((T[:,:,[0,2]].min(1)-0.1)/CEL).astype(int); mx = np.floor((T[:,:,[0,2]].max(1)+0.1)/CEL).astype(int)  # folga de 10 cm: borda de célula
    for i in range(len(T)):
        for cx in range(mn[i,0], mx[i,0]+1):
            for cz in range(mn[i,1], mx[i,1]+1):
                g[(cx,cz)].append(i)
    return {k: np.array(v) for k, v in g.items()}
def dist_pt_tri(p, A, B, C):
    # distância exata ponto-triângulo (vetorizado nos triângulos), Ericson
    ab = B-A; ac = C-A; ap = p-A
    d1 = (ab*ap).sum(1); d2 = (ac*ap).sum(1)
    bp = p-B; d3 = (ab*bp).sum(1); d4 = (ac*bp).sum(1)
    cp = p-C; d5 = (ab*cp).sum(1); d6 = (ac*cp).sum(1)
    va = d3*d6 - d5*d4; vb = d5*d2 - d1*d6; vc = d1*d4 - d3*d2
    den = va+vb+vc; den = np.where(np.abs(den)<1e-20, 1e-20, den)
    v = vb/den; w = vc/den
    Q = A + ab*v[:,None] + ac*w[:,None]
    # regiões de borda/vértice
    out = np.zeros(len(A), bool)
    m = (d1<=0)&(d2<=0); Q[m] = A[m]; out |= m
    m = (~out)&(d3>=0)&(d4<=d3); Q[m] = B[m]; out |= m
    m = (~out)&(d6>=0)&(d5<=d6); Q[m] = C[m]; out |= m
    m = (~out)&(vc<=0)&(d1>=0)&(d3<=0); t = d1/np.where(d1-d3==0,1e-20,d1-d3); Q[m] = (A+ab*t[:,None])[m]; out |= m
    m = (~out)&(vb<=0)&(d2>=0)&(d6<=0); t = d2/np.where(d2-d6==0,1e-20,d2-d6); Q[m] = (A+ac*t[:,None])[m]; out |= m
    m = (~out)&(va<=0)&((d4-d3)>=0)&((d5-d6)>=0); t = (d4-d3)/np.where((d4-d3)+(d5-d6)==0,1e-20,(d4-d3)+(d5-d6)); Q[m] = (B+(C-B)*t[:,None])[m]
    return np.linalg.norm(p-Q, axis=1)
def dist_min(P, T, g):
    out = np.full(len(P), 9e9)
    cel = np.floor(P[:,[0,2]]/CEL).astype(int)
    for i in range(len(P)):
        ids = g.get((cel[i,0], cel[i,1]))
        if ids is None: continue
        t = T[ids]; out[i] = dist_pt_tri(P[i], t[:,0], t[:,1], t[:,2]).min()
    return out
def altura_chao(P, T, g):
    # maior y de face de chão cuja projeção xz contém o ponto (nan se nenhuma)
    out = np.full(len(P), np.nan)
    cel = np.floor(P[:,[0,2]]/CEL).astype(int)
    for i in range(len(P)):
        ids = g.get((cel[i,0], cel[i,1]))
        if ids is None: continue
        t = T[ids]; a, b, c = t[:,0][:,[0,2]], t[:,1][:,[0,2]], t[:,2][:,[0,2]]; p = P[i,[0,2]]
        v0 = c-a; v1 = b-a; v2 = p-a
        d00=(v0*v0).sum(1); d01=(v0*v1).sum(1); d11=(v1*v1).sum(1); d20=(v2*v0).sum(1); d21=(v2*v1).sum(1)
        den = d00*d11-d01*d01; den = np.where(np.abs(den)<1e-12, 1e-12, den)
        u = (d11*d20-d01*d21)/den; v = (d00*d21-d01*d20)/den
        ok = (u>=-1e-4)&(v>=-1e-4)&(u+v<=1+1e-4)
        if ok.any():
            y = t[:,0,1] + u*(t[:,2,1]-t[:,0,1]) + v*(t[:,1,1]-t[:,0,1])
            out[i] = y[ok].max()
    return out
