import math,sys
L=[l.split() for l in open("log_teste3.txt")]
R=[]
for p in L:
    d=dict(x.split("=",1) for x in p[1:]); d["t"]=float(p[0]); R.append(d)
for k in ("s","y","hx","hy","hz","peso"): 
    for r in R: r[k]=float(r[k])
saltos=[]
for a,b in zip(R,R[1:]):
    dt=b["t"]-a["t"]
    if dt<=0: continue
    dp=math.dist((a["hx"],a["hy"],a["hz"]),(b["hx"],b["hy"],b["hz"]))
    if dp/dt>3.0: saltos.append((round(b["t"],2),b["f"],round(dp*100,1),b["clipe"][-22:],b["calc"],round(b["peso"],2)))
print("quadros",len(R),"| saltos do quadril (>3 m/s):",len(saltos)); print(saltos[:25])
top=[r for r in R if r["f"]=="1" or (r["f"]=="0" and r["s"]>float(sys.argv[1]))]
if top: print("no patamar de cima: quadril y min/max", round(min(r["hy"] for r in top),3), round(max(r["hy"] for r in top),3), "| cápsula y", round(min(r["y"] for r in top),3), round(max(r["y"] for r in top),3), "| escada ativa em", sum(1 for r in top if r["calc"]=="True"), "de", len(top))
