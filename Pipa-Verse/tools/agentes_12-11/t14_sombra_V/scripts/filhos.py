import pickle,sys,re,collections
gos, trs, comp_go, mf, mr = pickle.load(open('idx.pkl','rb'))
alvo=sys.argv[1]
pid=[tid for tid,t in trs.items() if gos.get(t.get('go'),{}).get('name')==alvo]
print(alvo,len(pid))
c=collections.Counter()
for tid,t in trs.items():
    if t.get('pai') in pid: c[re.sub(r'[_.]?\d+$','',gos.get(t.get('go'),{}).get('name','?'))]+=1
for k,v in c.most_common(): print(v,k)
