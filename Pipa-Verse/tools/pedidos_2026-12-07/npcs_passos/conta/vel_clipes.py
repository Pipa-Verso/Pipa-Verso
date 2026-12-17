# Velocidade natural de clipes Humanoid (.anim YAML) pelo pe de apoio: le RootT/RootQ e LeftFootT/RightFootT
# (unidades normalizadas = metros / humanScale), amostra a 120 Hz por interpolacao Hermite das chaves e mede, no trecho em que o
# pe esta mais baixo (apoio), a velocidade horizontal do pe em relacao a raiz (no espaco da raiz). Uso: python -I vel_clipes.py <anim>...
import re, sys, math
def ler(path):
    txt = open(path, encoding='utf-8', errors='ignore').read()
    curvas = {}
    # blocos de m_FloatCurves: "curve: ... m_Curve: [chaves] ... attribute: X"
    for m in re.finditer(r"- serializedVersion: 2\n    curve:\n(.*?)\n    attribute: (\S[^\n]*)", txt, re.S):
        corpo, attr = m.group(1), m.group(2).strip()
        ks = []
        for k in re.finditer(r"time: ([-\d.eE]+)\n\s+value: ([-\d.eE]+)\n\s+inSlope: ([-\d.eE]+|Infinity|-Infinity)\n\s+outSlope: ([-\d.eE]+|Infinity|-Infinity)", corpo):
            f = lambda s: float(s) if 'Infinity' not in s else 0.0
            ks.append((float(k.group(1)), float(k.group(2)), f(k.group(3)), f(k.group(4))))
        if ks: curvas[attr] = ks
    stop = float(re.search(r"m_StopTime: ([\d.eE-]+)", txt).group(1))
    return curvas, stop
def av(ks, t):
    if t <= ks[0][0]: return ks[0][1]
    if t >= ks[-1][0]: return ks[-1][1]
    for i in range(len(ks)-1):
        t0,v0,_,o0 = ks[i]; t1,v1,i1,_ = ks[i+1]
        if t0 <= t <= t1:
            h = t1-t0; s = (t-t0)/h
            h00=2*s**3-3*s**2+1; h10=s**3-2*s**2+s; h01=-2*s**3+3*s**2; h11=s**3-s**2
            return h00*v0+h10*h*o0+h01*v1+h11*h*i1
def qrot_inv(q, v):
    # gira v pelo inverso do quaternion q=(x,y,z,w)
    x,y,z,w = q; x,y,z = -x,-y,-z
    tx = 2*(y*v[2]-z*v[1]); ty = 2*(z*v[0]-x*v[2]); tz = 2*(x*v[1]-y*v[0])
    return (v[0]+w*tx+(y*tz-z*ty), v[1]+w*ty+(z*tx-x*tz), v[2]+w*tz+(x*ty-y*tx))
for path in sys.argv[1:]:
    c, L = ler(path)
    N = 240; dt = L/N
    print(f"== {path.split('/')[-1]}  ciclo {L:.4f} s")
    rt0 = [av(c['RootT.'+a],0) for a in 'xyz']; rt1 = [av(c['RootT.'+a],L) for a in 'xyz']
    print(f"   RootT inicio {rt0} fim {rt1}  (avanço z por ciclo {rt1[2]-rt0[2]:+.4f} u)")
    for pe in ('LeftFoot','RightFoot'):
        ys=[]; zs=[]; xs=[]
        for i in range(N+1):
            t=i*dt
            f=[av(c[pe+'T.'+a],t) for a in 'xyz']
            ys.append(f[1]); zs.append(f[2]); xs.append(f[0])
        ymin=min(ys)
        # apoio = pe a menos de 0,02/0,745 u do minimo (o mesmo criterio do medidor: 2 cm no corpo do jogador)
        lim = ymin + 0.02/0.745
        ap=[i for i in range(N+1) if ys[i]<=lim]
        # velocidade media do pe no apoio (regressao de z em t nos quadros de apoio, trechos continuos)
        trechos=[]; cur=[ap[0]]
        for i in ap[1:]:
            if i==cur[-1]+1: cur.append(i)
            else: trechos.append(cur); cur=[i]
        trechos.append(cur)
        for tr in trechos:
            if len(tr)<4: continue
            tt=[i*dt for i in tr]; zz=[zs[i] for i in tr]
            mt=sum(tt)/len(tt); mz=sum(zz)/len(zz)
            b=sum((a-mt)*(z-mz) for a,z in zip(tt,zz))/sum((a-mt)**2 for a in tt)
            print(f"   {pe}: apoio t={tt[0]:.3f}..{tt[-1]:.3f} s ({(tt[-1]-tt[0])/L*100:.0f}% do ciclo), pe z de {zz[0]:+.3f} a {zz[-1]:+.3f} u, vel no apoio {b:+.3f} u/s")
