# 06/12: para cada .asset de malha vazia (citados.txt), lista as cenas/prefabs/.asset que ainda citam o GUID dele.
import os,re,sys,collections
R=sys.argv[1]; raizes=sys.argv[2:]
lista=[l.strip() for l in open(os.path.join(os.path.dirname(__file__),"citados.txt"),encoding="utf-8") if l.strip()]
g2p={}
for p in lista:
    m=os.path.join(R,"PipaVerse-Unity63",p)+".meta"
    t=open(m,encoding="utf-8").read(); g2p[re.search(r"guid: ([0-9a-f]{32})",t).group(1)]=p
rx=re.compile(rb"guid: ([0-9a-f]{32})"); onde=collections.defaultdict(set)
for raiz in raizes:
    for d,_,fs in os.walk(raiz):
        for f in fs:
            if not f.endswith((".unity",".prefab",".asset")): continue
            fp=os.path.join(d,f)
            try: b=open(fp,"rb").read()
            except: continue
            for g in set(rx.findall(b)):
                g=g.decode()
                if g in g2p: onde[g2p[g]].add(fp.replace("\\","/"))
arq=collections.Counter(f for s in onde.values() for f in s)
print(f"{len(onde)} de {len(lista)} malhas ainda citadas; arquivos que citam:")
for f,n in arq.most_common(): print(f"  {n:4d}  {f}")
