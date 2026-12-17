# Lista os .cs de base/ que não existem em novo/ (apagados) e procura o GUID de cada um em cenas/prefabs/assets do Assets.
import os, sys, re
B='base'; N='novo'; S='D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts'; A='D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets'
extra = sys.argv[1:]  # scripts extras (caminho relativo a Scripts) a conferir
apag=[]
for r,_,fs in os.walk(B):
    for f in fs:
        if f.endswith('.cs'):
            rel=os.path.relpath(os.path.join(r,f),B)
            if not os.path.exists(os.path.join(N,rel)): apag.append(rel)
apag += extra
g={}
for rel in apag:
    m=os.path.join(S,rel)+'.meta'
    if os.path.exists(m):
        g[re.search(r'guid: (\w+)',open(m).read()).group(1)]=rel
print('apagados',len(apag)); [print(' ',a) for a in sorted(apag)]
achou={}
for r,ds,fs in os.walk(A):
    for f in fs:
        if f.endswith(('.unity','.prefab','.asset','.controller','.playable')):
            p=os.path.join(r,f)
            try: t=open(p,'rb').read()
            except: continue
            for gu,rel in g.items():
                if gu.encode() in t: achou.setdefault(rel,[]).append(p)
print('REFERENCIAS:',achou if achou else 'nenhuma')
