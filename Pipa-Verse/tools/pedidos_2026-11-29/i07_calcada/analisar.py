# Carrega Calcadas_t18 e Preenchimento_frestas_t18 e mede: o que do preenchimento fica EM CIMA/SOBRE a calçada
import numpy as np, pickle, sys
from malha_unity import ler, ilhas
B=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/"
def tris_sub(m,k):
    s=m["subs"][k]; tam=2 if m["fmt"]==0 else 4
    i=m["idx"][s["firstByte"]//tam: s["firstByte"]//tam+s["indexCount"]]+s["baseVertex"]
    return i.reshape(-1,3)
if __name__=="__main__":
    out={}
    for nome in ("Calcadas_t18","Preenchimento_frestas_t18","Calcada_encosto_T1_t18"):
        m=ler(B+nome+".asset"); print(nome, m["nv"], len(m["subs"]), "stride",m["stride"])
        out[nome]=dict(pos=m["pos"], subs=[tris_sub(m,k) for k in range(len(m["subs"]))])
    pickle.dump(out,open("malhas.pkl","wb"))
