# fotos rente: olho 3 cm acima do chão medido no pior ponto, olhando na horizontal para a parede (vão = fresta com luz)
import json,math,re,sys
fase=sys.argv[1]; nomes=sys.argv[2].split(','); arq=sys.argv[3] if len(sys.argv)>3 else 'varredura_antes.jsonl'
D={}
for l in open(arq,encoding='utf-8'): x=json.loads(l); D[x['u']]=x
out=[]
for n in nomes:
  x=D[n]; cx,cy,cz=x['centro']; safe=re.sub(r'[^A-Za-z0-9_]','_',n)
  pts=re.findall(r'(-?\d+)@\((-?\d+),(\d),(-?\d+),(\d+),(-?\d+),(\d)\)',x['piores'])
  for i,(v,a1,a2,b1,b2,c1,c2) in enumerate(pts[:1] + ([pts[len(pts)//2]] if len(pts)>2 else [])):
    px=float(a1+'.'+a2); py=float(b1+'.'+b2); pz=float(c1+'.'+c2); g=py-int(v)/1000
    ang=math.degrees(math.atan2(px-cx,pz-cz))
    out.append(f"{px:.2f} {g+0.03:.3f} {pz:.2f} {ang:.0f} 1.6 0.0 {fase}_{safe}_rente{i}.png")
  out.append(f"{(px if pts else cx):.2f} {(g if pts else x['base']):.2f} {(pz if pts else cz):.2f} {ang+30 if pts else 0:.0f} 7 1.2 {fase}_{safe}_geral.png")
open('foto_arg.txt','w').write('\n'.join(out)+'\n'); print(len(out))
