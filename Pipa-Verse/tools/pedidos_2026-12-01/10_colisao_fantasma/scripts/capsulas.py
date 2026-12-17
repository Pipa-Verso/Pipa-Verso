import sys, base, collections; base.carregar(sys.argv[1]); from base import *
cnt = collections.Counter(); ex = collections.defaultdict(list)
for c in COL:
    if c["cls"] not in ("136","135"): continue
    gid = c["go"]; tid = GO2TR.get(gid)
    if not tid: 
        cnt[("sem-transform", c["cls"])] += 1; continue
    k = (ativo_hier(tid), c["en"], MF.get(gid) is not None, caminho(tid).split("/")[1] if "/" in caminho(tid) else caminho(tid))
    cnt[k] += 1
    if len(ex[k]) < 2: ex[k].append((caminho(tid), tuple(round(float(x),2) for x in mundo(tid)[0])))
for k, n in cnt.most_common(): print(n, k, ex.get(k))
