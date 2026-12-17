# Monta final/ = o que vai para o Assets: para cada .cs tocado (tocados.txt), merge de 3 vias
# (Assets de agora, base/ das 21:33, novo/). Apagados: confere que o Assets ainda é igual ao base (senão avisa).
import os, subprocess, shutil, filecmp, sys
S='D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts'
shutil.rmtree('final', ignore_errors=True)
conflito=False; subs=[]
for f in open('tocados.txt',encoding='utf-8').read().split():
    b,n,a='base/'+f,'novo/'+f,S+'/'+f
    if not os.path.exists(n):
        if os.path.exists(a) and os.path.exists(b) and not filecmp.cmp(a,b,shallow=False): print('APAGADO MAS MUDOU NO ASSETS:',f); conflito=True
        subs.append(f'PipaVerse/Scripts/{f}|'); continue
    os.makedirs(os.path.dirname('final/'+f) or 'final', exist_ok=True)
    if not os.path.exists(b) or filecmp.cmp(a,b,shallow=False) if os.path.exists(a) else True:
        shutil.copyfile(n,'final/'+f); how='novo'
    else:
        r=subprocess.run(['git','merge-file','-p',a,b,n],capture_output=True)
        open('final/'+f,'wb').write(r.stdout); how=f'merge (conflitos={r.returncode})'
        if r.returncode!=0: conflito=True
    subs.append(f'PipaVerse/Scripts/{f}|{os.path.abspath("final/"+f)}')
    if how!='novo': print(f,how)
open('compilar/subs_final.txt','w',encoding='utf-8').write('\n'.join(subs)+'\n')
print('CONFLITO' if conflito else 'OK', len(subs))
