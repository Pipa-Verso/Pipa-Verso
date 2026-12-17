from base02 import *
import collections, glob, re
gmap = {}
for f in glob.glob(U+"Assets/PipaVerse/**/*.meta", recursive=True):
    try:
        t=open(f,encoding="utf-8",errors="ignore").read(300); m=re.search(r"guid: (\w+)",t)
        if m: gmap[m.group(1)]=f[len(U):-5]
    except: pass
c=collections.Counter()
for ti,(g,fa,p,r,s) in trs.items():
    n=gos[g][0]
    if re.match(r"(Poste|PosteEnergia)",n) and g in mf:
        cam=caminho(fa); grp=re.sub(r"\d+","#",n)
        c[(cam.split("/")[1] if "/" in cam else cam, grp, gmap.get(mf[g][1],mf[g][1]))]+=1
for k,v in sorted(c.items()): print(v,k)
