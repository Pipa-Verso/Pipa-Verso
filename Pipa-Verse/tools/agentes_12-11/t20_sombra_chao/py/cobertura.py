# t20: rasteriza faces deitadas (normal y>0.9) das malhas de chão do Parque numa grade e acha sobreposições
import malhas, numpy as np, sys, pickle
B='D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/'
O=np.array([778.0,0,354.0]); STEP=float(sys.argv[5]) if len(sys.argv)>5 else 0.25
X0,X1,Z0,Z1=[float(a) for a in sys.argv[1:5]] if len(sys.argv)>4 else (690,835,255,425)
nx=int((X1-X0)/STEP); nz=int((Z1-Z0)/STEP)
cam=malhas.ler(B+'Malhas/Caminhos.asset')
fontes={}
for fid,(n,p,t) in cam.items(): fontes[n]=(p,t,0.0 if not n.startswith('Praca') else 0.02)
for f in ['Recortes/Trilha_Alameda_2.001_zf.asset','Recortes/Bairro_Parque_Calcada_interna.asset','Recortes/Bairro_Parque_Piso_quarteiroes.asset','Recortes/Bairro_Parque_Calcada_externa.asset']:
    for fid,(n,p,t) in malhas.ler(B+f).items(): fontes[n]=(p,t,0.0)
del fontes['Trilha_Alameda_2.001']  # cena usa a _zf
camadas={}
for n,(p,tris,dy) in fontes.items():
    P=np.array(p)+O+np.array([0,dy,0])
    H=np.full((len(tris),nx,nz),np.nan) if False else None
    for si,T in enumerate(tris):
        g=np.full((nx,nz),np.nan)
        for a,b,c in T:
            A,Bv,C=P[a],P[b],P[c]; nrm=np.cross(Bv-A,C-A); l=np.linalg.norm(nrm)
            if l<1e-9 or abs(nrm[1]/l)<0.9: continue
            xs=[A[0],Bv[0],C[0]]; zs=[A[2],Bv[2],C[2]]
            i0=max(0,int((min(xs)-X0)/STEP)); i1=min(nx-1,int((max(xs)-X0)/STEP)+1)
            j0=max(0,int((min(zs)-Z0)/STEP)); j1=min(nz-1,int((max(zs)-Z0)/STEP)+1)
            if i0>i1 or j0>j1: continue
            ii,jj=np.meshgrid(np.arange(i0,i1+1),np.arange(j0,j1+1),indexing='ij')
            px=X0+(ii+0.5)*STEP; pz=Z0+(jj+0.5)*STEP
            d=(Bv[2]-C[2])*(A[0]-C[0])+(C[0]-Bv[0])*(A[2]-C[2])
            if abs(d)<1e-12: continue
            w1=((Bv[2]-C[2])*(px-C[0])+(C[0]-Bv[0])*(pz-C[2]))/d
            w2=((C[2]-A[2])*(px-C[0])+(A[0]-C[0])*(pz-C[2]))/d
            w3=1-w1-w2; m=(w1>=-1e-6)&(w2>=-1e-6)&(w3>=-1e-6)
            y=w1*A[1]+w2*Bv[1]+w3*C[1]
            cur=g[ii[m],jj[m]]; g[ii[m],jj[m]]=np.where(np.isnan(cur),y[m],np.maximum(cur,y[m]))
        if np.any(~np.isnan(g)): camadas[(n,si)]=g
pickle.dump((X0,Z0,STEP,camadas),open(sys.argv[6] if len(sys.argv)>6 else 'camadas.pkl','wb'))
for k,g in camadas.items():
    v=g[~np.isnan(g)]; print(k,'celulas',v.size,'area m2',v.size*STEP*STEP,'y',round(v.min(),3),round(v.max(),3))
