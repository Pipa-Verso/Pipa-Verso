import os, re, pickle, collections
from mundo import *
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets"
gs = collections.Counter(v[1] for v in MF.values() if v[1])
mapa = {}
for d, _, fs in os.walk(RAIZ):
    if "Gerado" in d and "Setores" in d: continue
    for f in fs:
        if f.endswith(".meta"):
            try:
                g = re.search(r"guid: (\w+)", open(os.path.join(d, f), encoding="utf-8", errors="ignore").read(400))
            except Exception: continue
            if g and g.group(1) in gs: mapa[g.group(1)] = os.path.join(d, f[:-5])
pickle.dump(mapa, open("guids.pkl", "wb"))
ext = collections.Counter(os.path.splitext(p)[1].lower() for p in mapa.values())
print(len(gs), len(mapa), ext)
