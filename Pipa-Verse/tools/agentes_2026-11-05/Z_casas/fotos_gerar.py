# gera foto_arg.txt: para cada unidade pedida, 2 fotos rente ao chão no pior ponto do contorno (de fora) + 1 geral
import json,math,re,sys
fase=sys.argv[1]; nomes=sys.argv[2].split(',') ; arq=sys.argv[3] if len(sys.argv)>3 else 'varredura_antes.jsonl'
D={json.loads(l)['u']:json.loads(l) for l in open(arq,encoding='utf-8')}
out=[]
for n in nomes:
  x=D[n]; cx,cy,cz=x['centro']
  pts=re.findall(r'(-?\d+)@\((-?\d+),(\d),(-?\d+),(\d+),(-?\d+),(\d)\)',x['piores'])
  safe=re.sub(r'[^A-Za-z0-9_]','_',n)
  if pts:
    v,a1,a2,b1,b2,c1,c2=pts[0]; px=float(a1+'.'+a2); py=float(b1+'.'+b2); pz=float(c1+'.'+c2)
  else:
    px,py,pz=cx,x['base'],cz
  ang=math.degrees(math.atan2(px-cx,pz-cz))
  out.append(f"{px:.2f} {py-0.05:.2f} {pz:.2f} {ang:.0f} 3.5 0.35 {fase}_{safe}_perto.png")
  out.append(f"{px:.2f} {py-0.05:.2f} {pz:.2f} {ang+35:.0f} 9 1.6 {fase}_{safe}_geral.png")
open('foto_arg.txt','w').write('\n'.join(out)+'\n'); print('\n'.join(out))
