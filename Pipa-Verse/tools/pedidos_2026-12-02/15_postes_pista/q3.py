from ler_cena import *
import sys
kids=collections.defaultdict(list) if False else {}
for t,o in tr.items(): kids.setdefault(o.get('father',0),[]).append(t)
def comps(t):
    g=objs[tr[t]['go']]; r=[]
    for c in g['comps']:
        if c in objs: r.append((objs[c]['t'], objs[c].get('mesh','')[:90]))
    return r
def dump(t,d=0):
    print('  '*d, t, name(t), np.round(world(t)[:3,3],2), [x for x in comps(t) if x[0]!=4])
    for c in kids.get(t,[]): dump(c,d+1)
for n in sys.argv[1:]:
    for t in tr:
        if name(t)==n: dump(t)
