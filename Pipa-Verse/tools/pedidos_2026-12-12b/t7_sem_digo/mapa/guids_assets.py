# GUIDs dos assets da lista_apagar.txt procurados em cenas/prefabs/assets/materiais de todo o Assets (fora os próprios apagados).
import os, re, glob
P='D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets'; PV=P+'/PipaVerse'
alvos=[]
for l in open('lista_apagar.txt',encoding='utf-8'):
    l=l.split('#')[0].strip()
    if not l: continue
    for c in glob.glob(PV+'/'+l.rstrip('/')):
        if os.path.isdir(c):
            alvos.append(c)
            for r,_,fs in os.walk(c):
                alvos += [os.path.join(r,f) for f in fs if not f.endswith('.meta')]
                alvos += [os.path.join(r,d) for d in _]
        else: alvos.append(c)
g={}
for a in alvos:
    m=a+'.meta'
    if os.path.exists(m):
        mm=re.search(r'guid: (\w+)',open(m,encoding='utf-8',errors='replace').read())
        if mm: g[mm.group(1)]=a
dentro=set(os.path.normcase(os.path.abspath(a)) for a in alvos)
print('alvos',len(alvos),'guids',len(g))
achou={}
for r,ds,fs in os.walk(P):
    for f in fs:
        if f.endswith(('.unity','.prefab','.asset','.mat','.controller','.playable','.anim','.overrideController')):
            p=os.path.join(r,f)
            if os.path.normcase(os.path.abspath(p)) in dentro: continue
            try: t=open(p,'rb').read()
            except: continue
            for gu,a in g.items():
                if gu.encode() in t: achou.setdefault(a,[]).append(p)
print('REFERENCIAS:')
for a,ps in achou.items(): print(' ',a,'<-',ps[:5])
print('FIM', 'nenhuma' if not achou else len(achou))
