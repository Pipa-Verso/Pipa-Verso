# extrai cada malha do Lago_v3.asset (várias malhas num arquivo) para lago_<nome>.npz (pos, tris por submalha)
import re,numpy as np,os
from malha_unity import ler
from analisar import tris_sub
p=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Lago_v3.asset"
txt=open(p,encoding="utf-8").read(); partes=re.split(r"\n--- !u!43 &(-?\d+)\n",txt)
for i in range(1,len(partes),2):
    body="%YAML 1.1\n--- !u!43 &"+partes[i]+"\n"+partes[i+1]; nm=re.search(r"m_Name: (.*)",body).group(1).strip()
    if nm not in ("Chao_lago_v3","Lago_agua_v3","Chao_lago_margem_v3"): continue
    f="tmp_"+nm+".asset"; open(f,"w",encoding="utf-8").write(body); m=ler(f); os.remove(f)
    np.savez("lago_"+nm+".npz",pos=m["pos"],**{"s%d"%k:tris_sub(m,k) for k in range(len(m["subs"]))})
    print(nm,m["nv"],len(m["subs"]))
