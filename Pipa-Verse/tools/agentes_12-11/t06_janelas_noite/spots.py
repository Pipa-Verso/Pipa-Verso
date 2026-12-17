import csv,math,os
os.chdir(os.path.dirname(os.path.abspath(__file__)))   # rodada2: o aplicar.sh chamava de tools/ e o CSV não era achado (spots.txt vazio)
R=list(csv.DictReader(open('bake_vidros.csv'),delimiter=';'))
for r in R:
  for k in r: r[k]=float(r[k].replace(',','.'))
vila=[r for r in R if r['grupo']>=100000]; outros=[r for r in R if r['grupo']<100000]
print('total',len(R),'vila(aberturas)',len(vila),'outros',len(outros))
def score(lst,c,n):
  cam=(c['x']+n[0]*14,c['z']+n[1]*14); cnt=0
  for r in lst:
    dx=r['x']-cam[0]; dz=r['z']-cam[1]; d=math.hypot(dx,dz)
    if d<3 or d>45: continue
    if (dx*-n[0]+dz*-n[1])/d<0.5: continue
    if r['nx']*-dx/d+r['nz']*-dz/d<0.3: continue
    cnt+=1
  return cnt,cam
for name,lst in (('vila',vila),('outros',outros)):
  best=None
  for r in lst[::max(1,len(lst)//500)]:
    s,cam=score(lst,r,(r['nx'],r['nz']))
    if r['y']>25: continue
    if not best or s>best[0]: best=(s,cam,r)
  s,cam,r=best; print('SPOT',name,s,'%.1f;%.1f;%.1f;%.1f;%.1f;%.1f'%(cam[0],r['y']+2,cam[1],r['x'],r['y'],r['z']))
xs=[r['x'] for r in outros]; zs=[r['z'] for r in outros]
print('x',min(xs),max(xs),'z',min(zs),max(zs))
