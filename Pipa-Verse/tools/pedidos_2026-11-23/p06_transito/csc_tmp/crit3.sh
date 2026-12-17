criterios(){ grep -a "^${ROT}_arena[AB]: " "$RES" | PYTHONIOENCODING=utf-8 python -c "
import sys,re; ls=sys.stdin.read().splitlines(); A=[x for x in ls if '_arenaA: ' in x]; B=[x for x in ls if '_arenaB: ' in x]
if not A or not B: print('SEM MEDIDA (falta a tomada '+('A' if not A else 'B')+')'); sys.exit(2)
a,l=A[0],B[0]
ga=lambda k,t=float: t(re.search(k+r'=(-?[\d.]+)',a).group(1))
g=lambda k,t=float: t(re.search(k+r'=(-?[\d.]+)',l).group(1))
n=ga('amostras',int)+g('amostras',int); v=max(ga('vista_max',int),g('vista_max',int)); p=max(ga('pen_max'),g('pen_max')); pa0=ga('parado_max_na_vista'); pa=max(pa0,g('parado_max_na_vista')); rm=g('rodas_medidas',int); rp=g('roda_pior_cm'); rf=g('rodas_flutuando',int); ren=g('rodas_enterradas',int)
pm=g('pares_malha_medidos',int); sl=g('pecas_sem_leitura',int); mm=g('malha_max_vertices',int); at=g('amostras_atravessa_gente_poste',int); am=g('atravessa_max')
seg=n/10.0
ok=[('MEDIU', n>=2900, f'{n} amostras ({seg:.0f} s de 5 min)'), ('vista<=6', v<=6, f'vista_max={v}'), ('colisor x colisor', p<=0.0005, f'pen_max={p:.3f} m'),
    ('malha x casca', mm==0 and (pm==0 or sl==0), f'pares_proximos={pm} vertices_dentro_max={mm} pecas_sem_leitura={sl}'),
    ('gente/poste', at==0, f'amostras_atravessando={at} max={am:.3f} m'), ('rodas +-8 mm', rm>0 and abs(rp)<=0.8 and rf==0 and ren==0, f'rodas={rm} pior={rp:.1f} cm flutuando={rf} enterradas={ren}'),
    ('parado<=6 s', pa<=6.0, f'parado_max={pa:.1f} s')]
for nome,b,txt in ok: print(f'  {\"PASSA\" if b else \"FALHA\"}  {nome}: {txt}')
tudo=all(b for _,b,_ in ok); print('RESULTADO: '+('PASSA' if tudo else 'FALHA')); sys.exit(0 if tudo else 1)"; }
