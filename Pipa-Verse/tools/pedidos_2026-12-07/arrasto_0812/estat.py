# 08/12: estatística do resumo do medidor — por pé, separando crianças paradas (v < 0,15) e andando/correndo.
import re,sys
for f in sys.argv[1:]:
    t=open(f,encoding='utf-8',errors='replace').read().replace('\n','\n')
    grupos={'parado':[],'andando':[]}
    for m in re.finditer(r'(Empinador_\S+) v ([0-9]+,[0-9]+) m/s.*?arrasto no apoio: E ([0-9]+,[0-9]) cm.*?D ([0-9]+,[0-9]) cm',t):
        v=float(m.group(2).replace(',','.')); g='parado' if v<0.15 else 'andando'
        grupos[g]+= [float(m.group(3).replace(',','.')), float(m.group(4).replace(',','.'))]
    out=[]
    for g,vals in grupos.items():
        if not vals: continue
        vals.sort(); n=len(vals)
        out.append('%s: %d pés, até 2,2 cm %d, até 3 cm %d, mediana %.1f, máx %.1f cm'%(g,n,sum(v<=2.2 for v in vals),sum(v<=3 for v in vals),vals[n//2],vals[-1]))
    sys.stdout.buffer.write((f.split('arrasto_0812/')[-1]+' | '+' | '.join(out)+'\n').encode('utf-8'))
