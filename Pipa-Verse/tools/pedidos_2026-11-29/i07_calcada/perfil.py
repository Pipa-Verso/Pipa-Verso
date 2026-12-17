# Perfil vertical: em cada ponto (x,z), todas as faces de todas as malhas de chão que passam ali (y, objeto, submalha, material).
import numpy as np, pickle, sys
from malha_unity import ler
from analisar import tris_sub
A=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
OBJ={"Calcadas":"Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset",
"Preench":"Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset",
"Encosto":"Environment/Shops/Shared/MalhasCortadas/Calcada_encosto_T1_t18.asset",
"Asfalto":"Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Asfalto.asset",
"Canteiros":"Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Canteiros_centrais.asset",
"Margem":"Cenario/ReeloCity/Recortes/Chao_lago_margem_v3_zf.asset",
"Grama":"Cenario/ReeloCity/MalhaViaria/Chao_grama_cidade_subestacao.asset",
"Branca":"Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Sinalizacao_branca.asset",
"Amarela":"Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Sinalizacao_amarela.asset",
"Lotes":"Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Quadras_novas_lotes.asset",
"Pracas":"Cenario/ReeloCity/MalhaViaria/Pracas_novas.asset","LotesRem":"Cenario/ReeloCity/MalhaViaria/Lotes_predios_removidos_T1.asset"}
NPZ={"ChaoLago":("lago_Chao_lago_v3.npz",-0.03),"AguaLago":("lago_Lago_agua_v3.npz",0.0)}
OFF={"Margem":0.006}
def fontes():
    for n,p in OBJ.items():
        m=ler(A+p); P=m["pos"].copy(); P[:,1]+=OFF.get(n,0.0)
        yield n,P,[tris_sub(m,k) for k in range(len(m["subs"]))]
    for n,(f,dy) in NPZ.items():
        z=np.load(f); P=z["pos"].copy(); P[:,1]+=dy
        yield n,P,[z[k] for k in sorted(z.files) if k!="pos"]
EXTRA_NOMES=("Piso_quarteiroes","Calcada_externa","Calcada_interna","Rua_anel_asfalto","Linhas_rua","Calcada_saida_","Rua_saida_")
def extras():
    """malhas dos bairros (Recortes/*), com o Transform do objeto aplicado (posição/rotação/escala do mundo)"""
    from mundo import GO, TR, MF, mundo, qrot
    mapa = pickle.load(open("guids.pkl", "rb"))
    for tid, t in TR.items():
        if t["stripped"]: continue
        g = t["go"]; n = GO.get(g, {}).get("nome", "")
        if g not in MF or not n.startswith(EXTRA_NOMES): continue
        p = mapa.get(MF[g][1])
        if not p or not p.endswith(".asset") or MF[g][0] != "4300000": continue
        m = ler(p)
        if m["nv"] == 0: continue
        Pw, Rq, S = mundo(tid)
        P = np.array([np.array(Pw) + qrot(Rq, np.array(S) * v) for v in m["pos"]])
        yield n, P, [tris_sub(m, k) for k in range(len(m["subs"]))]
_fontes_base = fontes
def fontes():
    yield from _fontes_base()
    yield from extras()
def carregar(caixa):
    x0,x1,z0,z1=caixa; out=[]
    for n,P,TT in fontes():
        for k,T in enumerate(TT):
            if not len(T): continue
            c=P[T]; ok=(c[:,:,0].max(1)>=x0)&(c[:,:,0].min(1)<=x1)&(c[:,:,2].max(1)>=z0)&(c[:,:,2].min(1)<=z1)
            if ok.any(): out.append((n,k,c[ok]))
    return out
def em(dados,x,z):
    r=[]
    for n,k,c in dados:
        a,b,cc=c[:,0],c[:,1],c[:,2]; v0=b-a; v1=cc-a; d=v0[:,0]*v1[:,2]-v0[:,2]*v1[:,0]
        with np.errstate(all="ignore"):
            u=((x-a[:,0])*v1[:,2]-(z-a[:,2])*v1[:,0])/d; v=(v0[:,0]*(z-a[:,2])-v0[:,2]*(x-a[:,0]))/d
        ok=(np.abs(d)>1e-12)&(u>=-1e-7)&(v>=-1e-7)&(u+v<=1+1e-7)
        for i in np.where(ok)[0]: r.append((float(a[i,1]+u[i]*v0[i,1]+v[i]*v1[i,1]),n,k))
    return sorted(r,reverse=True)
if __name__=="__main__":
    x=float(sys.argv[1]); z0,z1=float(sys.argv[2]),float(sys.argv[3])
    D=carregar((x-1,x+1,z0,z1)); pickle.dump(D,open("perfil_cache.pkl","wb"))
    for z in np.arange(z0,z1,float(sys.argv[4]) if len(sys.argv)>4 else 0.5):
        print("z %.2f  "%z+"  ".join("%s%d:%.3f"%(n,k,y) for y,n,k in em(D,x,z)))
# (extra) malhas do Bairro_Parque (posição do objeto 778, 0, 354; mesmo asset Chao/... lido por fileID)
