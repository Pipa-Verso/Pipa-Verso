import re,sys
for f in sys.argv[1:]:
    L=open(f,encoding='utf-8').read().splitlines(); print("==",f); print(L[0][:260]); print(L[1][:200])
    for l in L[2:]:
        g=lambda k:(re.search(k+r"=(\S*)",l) or [None,""])[1]
        pos=re.search(r"pos=\(([^)]*)\)",l).group(1); dg=re.search(r"digo=\(([^)]*)\) dj=(\S+)",l)
        print(l[:4],"k="+g("k"),pos,"d="+g("d"),"SALTO" if "SALTO" in l else "","v=("+re.search(r" v=\(([^)]*)\)",l).group(1)+")","G="+g("grounded"),"vS="+g("vSpeed"),"pl="+g("plan"),"dlg="+g("dlg"),"t='"+re.search(r"txt='([^']{0,18})",l).group(1),"dj="+(dg.group(2) if dg else ""))
