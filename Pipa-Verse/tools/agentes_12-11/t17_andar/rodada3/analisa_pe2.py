# t17 Fase E: analisador corrigido. Apoio = TORNOZELO parado na altura minima (+-6 mm) por >= 12 quadros (0,2 s).
# (o analisa_pe.py usava ponta+tornozelo a 3 cm do minimo e pegava o balanco do pe: dava +5,75 m/s, impossivel a 2,6 m/s)
# Mede: quanto o meio do pe (tornozelo+ponta) anda NO MUNDO durante o apoio. 0 = pe cravado no chao.
import sys,math,statistics as st
P="D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada3/med3_"
for nome,ritmo in (("antes_andar",1.0),("depois_andar",1.3),("antes_correr",1.0),("depois_correr",6.2/5.2)):
    R=[]
    for ln in open(P+nome+".txt",encoding='utf-8'):
        a=ln.split()
        if len(a)<25: continue
        f=lambda i: float(a[i])
        if f(0)<1.2: continue
        R.append((f(0),f(2),f(3),f(4),(f(6),f(7),f(8)),(f(10),f(11),f(12)),(f(18),f(19),f(20)),(f(22),f(23),f(24))))
    dx=R[-1][1]-R[0][1];dz=R[-1][3]-R[0][3];n=math.hypot(dx,dz);d=(dx/n,dz/n)
    pj=lambda x,z:x*d[0]+z*d[1]
    vb=n/(R[-1][0]-R[0][0])
    print(f"== {nome}: corpo {vb:.2f} m/s, ritmo {ritmo:.2f}x")
    for lado,it,ia in (("esq",4,6),("dir",5,7)):
        hy=[r[ia][1]-r[2] for r in R]; mn=min(hy)
        ap=[h<=mn+0.006 for h in hy]
        res=[]
        i=0
        while i<len(R):
            if not ap[i]: i+=1; continue
            j=i
            while j<len(R) and ap[j]: j+=1
            if j-i>=12:
                a,b=R[i],R[j-1]; T=b[0]-a[0]
                # meio do pé (tornozelo+ponta) no mundo
                m=lambda r:pj((r[it][0]+r[ia][0])/2,(r[it][2]+r[ia][2])/2)
                vpe=(m(b)-m(a))/T
                rel=((m(b)-pj(b[1],b[3]))-(m(a)-pj(a[1],a[3])))/T
                res.append((a[0],T,vpe,-rel, (m(b)-m(a))))
            i=j
        for r in res: print(f"   {lado} apoio t={r[0]:.2f} dur={r[1]:.2f}s pe_no_mundo={r[2]:+.2f} m/s (andou {r[4]*100:+.0f} cm no apoio) recuo_rel_corpo={r[3]:.2f}")
        if res:
            v=st.median([r[2] for r in res]); rc=st.median([r[3] for r in res]); du=st.median([r[1] for r in res]); dd=st.median([r[4] for r in res])
            print(f"   >> {lado}: {len(res)} apoios, ESCORREGÃO mediano {v:+.2f} m/s = {dd*100:+.0f} cm por passo ({100*v/vb:.0f}% da velocidade); clipe natural ≈ {rc/ritmo:.2f} m/s a 1x; precisaria ritmo {vb/(rc/ritmo):.2f}x")
