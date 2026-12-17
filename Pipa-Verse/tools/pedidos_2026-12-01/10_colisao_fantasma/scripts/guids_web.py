import os, pickle, sys
R = sys.argv[1]
G = {}
for dp, dn, fn in os.walk(R):
    for f in fn:
        if f.endswith(".meta"):
            p = os.path.join(dp, f)
            try:
                with open(p, encoding="utf-8", errors="replace") as h:
                    for l in h:
                        if l.startswith("guid:"): G[l.split()[1]] = os.path.relpath(p[:-5], R).replace("\\","/"); break
            except Exception: pass
pickle.dump(G, open(sys.argv[2],"wb")); print(len(G))
