# UV0 de uma malha .asset (lê m_Channels) e densidade de textura (UV por metro) nas faces de cima de uma caixa.
import re, numpy as np, sys
from malha_unity import ler
from analisar import tris_sub
def uv0(caminho):
    m=ler(caminho); txt=m["txt"]
    ch=re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)",txt)
    s,off,fmt,dim=[int(v) for v in ch[4]]
    assert fmt==0 and dim>=2, ch[4]
    raw=m["raw"].tobytes(); f=np.frombuffer(raw,dtype=np.float32).reshape(m["nv"],m["stride"]//4)
    return m, f[:,off//4:off//4+2].copy()
def densidade(caminho, caixa, off=(0,0,0), k=None):
    m,U=uv0(caminho); P=m["pos"]+np.array(off); x0,x1,z0,z1=caixa; out=[]
    for kk in (range(len(m["subs"])) if k is None else [k]):
        T=tris_sub(m,kk)
        if not len(T): continue
        c=P[T].mean(1); s=(c[:,0]>x0)&(c[:,0]<x1)&(c[:,2]>z0)&(c[:,2]<z1)
        for t in T[s]:
            a,b,cc=P[t]; n=np.cross(b-a,cc-a); A=np.linalg.norm(n)/2
            if A<1e-4 or abs(n[1])/(2*A)<0.9: continue
            ua,ub,uc=U[t]; Au=abs((ub[0]-ua[0])*(uc[1]-ua[1])-(uc[0]-ua[0])*(ub[1]-ua[1]))/2
            out.append(np.sqrt(Au/A))
    return np.array(out)
if __name__=="__main__":
    A=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
    for nome,p,off in (("Calcadas_t18 (MalhaViaria)","Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset",(0,0,0)),
                       ("Calcada_externa (Bairro_Parque)","Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_externa.asset",(778,0,354)),
                       ("Piso_quarteiroes (Bairro_Parque)","Cenario/ReeloCity/Recortes/Bairro_Parque_Piso_quarteiroes.asset",(778,0,354))):
        d=densidade(A+p,(640,930,205,241),off)
        if len(d): print("%-34s faces %5d  UV por metro: mediana %.3f  min %.3f  máx %.3f  -> ladrilho de %.2f m"%(nome,len(d),np.median(d),d.min(),d.max(),1/np.median(d)))
        else: print(nome,"sem faces na caixa")
