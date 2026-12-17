import os,re,pickle
RAIZ=r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
def nomes_mat(guids):
    want=set(guids); out={}
    for d,_,fs in os.walk(RAIZ):
        if "Setores" in d: continue
        for f in fs:
            if f.endswith(".mat.meta"):
                try: g=re.search(r"guid: (\w+)",open(os.path.join(d,f),encoding="utf-8",errors="ignore").read(300)).group(1)
                except Exception: continue
                if g in want: out[g]=os.path.join(d,f[:-5])
    return out
