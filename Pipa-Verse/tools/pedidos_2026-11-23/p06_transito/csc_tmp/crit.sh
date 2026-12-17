criterios(){ grep -a "^${ROT}_arena: " $R | head -1 | python -c "
import sys,re; l=sys.stdin.read()
if not l: print('SEM MEDIDA'); sys.exit(2)
v=int(re.search(r'vista_max=(\d+)',l).group(1)); p=float(re.search(r'pen_max=([\d.]+)',l).group(1)); pa=float(re.search(r'parado_max_na_vista=([\d.]+)',l).group(1))
rp=float(re.search(r'roda_pior_cm=(-?[\d.]+)',l).group(1)); rf=int(re.search(r'rodas_flutuando=(\d+)',l).group(1)); re_=int(re.search(r'rodas_enterradas=(\d+)',l).group(1)); rm=int(re.search(r'rodas_medidas=(\d+)',l).group(1))
ok = v<=6 and p<=0.0005 and pa<=6.0 and rm>0 and abs(rp)<=1.0 and rf==0 and re_==0
print(f'vista_max={v} (<=6) pen_max={p:.3f} (=0) parado_max={pa:.1f} s (<=6) rodas={rm} roda_pior={rp:.1f} cm (<=1) flutuando={rf} enterradas={re_} -> {\"PASSA\" if ok else \"FALHA\"}'); sys.exit(0 if ok else 1)"; }
