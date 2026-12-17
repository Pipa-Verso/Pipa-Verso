# T5 CORRETOR — analisa os CSV do t5c_prova.cs (arraste pelo mouse). Uso: python -I analisar_cq.py <pasta_saida> <tag>
import sys; sys.stdout.reconfigure(encoding="utf-8")
import sys, glob, os, math

def ler(f):
    L = [l.rstrip('\n').split(';') for l in open(f, encoding='utf-8')]
    cab = L[0]; rows = []
    for r in L[1:]:
        if len(r) < 10: continue
        d = {'k': int(r[0]), 'fase': r[1]}
        nums = [float(x) if x not in ('-', '') else float('nan') for x in r[2:]]
        d['mouseX'], d['bolX'], d['valor'], d['atr'], d['dt'] = nums[0:5]
        d['cam'] = nums[5:8]; d['camR'] = nums[8:11]; d['raiz'] = nums[11:14]; d['raizR'] = nums[14:17]; d['raizE'] = nums[17:20]
        d['hips'] = nums[20:23]; d['hipsR'] = nums[23:26]; d['head'] = nums[26:29]; d['headR'] = nums[29:32]
        d['headVP'] = nums[32:35]; d['peVP'] = nums[35:38]; d['altC'] = nums[38]; d['altV'] = nums[39]
        rows.append(d)
    return rows

def dist(a, b): return math.sqrt(sum((x - y) ** 2 for x, y in zip(a, b)))
def ang(a, b): return max(abs(((x - y + 180) % 360) - 180) for x, y in zip(a, b))

def resumo(rows):
    out = {}
    for fase in ('parado', 'arraste', 'solto'):
        fs = ['arraste', 'aperta', 'segura'] if fase == 'arraste' else [fase]
        idx = [i for i, r in enumerate(rows) if r['fase'] in fs and i > 0]
        if not idx: continue
        cam = [dist(rows[i]['cam'], rows[i-1]['cam']) * 1000 for i in idx]
        camR = [ang(rows[i]['camR'], rows[i-1]['camR']) for i in idx]
        raiz = [dist(rows[i]['raiz'], rows[i-1]['raiz']) * 1000 for i in idx]
        hipsR = [ang(rows[i]['hipsR'], rows[i-1]['hipsR']) for i in idx]
        # posição/altura aparente na prévia (px): cabeça e altura cabeça-pé
        hy = [abs(rows[i]['headVP'][1] - rows[i-1]['headVP'][1]) for i in idx]
        hx = [abs(rows[i]['headVP'][0] - rows[i-1]['headVP'][0]) for i in idx]
        alt = [abs((rows[i]['headVP'][1] - rows[i]['peVP'][1]) - (rows[i-1]['headVP'][1] - rows[i-1]['peVP'][1])) for i in idx]
        # vaivém do valor (mudança de sentido contra o mouse)
        dt = [rows[i]['dt'] for i in idx]
        out[fase] = dict(n=len(idx), camMax=max(cam), camSaltos=sum(c > 2 for c in cam), camRMax=max(camR), raizMax=max(raiz),
                         hipsRMax=max(hipsR), headYMax=max(hy), headXMax=max(hx), altMax=max(alt), altSaltos=sum(a > 1.5 for a in alt),
                         dtMax=max(dt), dt33=sum(d > 33.4 for d in dt), dtMed=sorted(dt)[len(dt)//2])
    # bolinha × mouse (o mouse do quadro k vale no quadro k+1) durante o arraste
    seg = [i for i, r in enumerate(rows) if r['fase'] in ('arraste', 'segura') and i > 0]
    out['bolMouseMax'] = max(abs(rows[i]['bolX'] - rows[i-1]['mouseX']) for i in seg)
    # vaivém do valor: sinal da variação contrário ao sinal da variação do mouse
    rev = 0
    for i in seg[1:]:
        dv = rows[i]['valor'] - rows[i-1]['valor']; dm = rows[i-1]['mouseX'] - rows[i-2]['mouseX'] if i >= 2 else 0
        if abs(dv) > 1e-3 and abs(dm) > 0.5 and dv * dm < 0: rev += 1
    out['vaivem'] = rev
    out['valor_atr_dif'] = max(abs(r['valor'] - r['atr']) if abs(r['valor']) >= 0.06 else abs(r['atr']) for r in rows if r['fase'] != 'parado')
    seg_ = [r for r in rows if r['fase'] == 'segura']; sol = [r for r in rows if r['fase'] == 'solto']
    out['soltar'] = (seg_[-1]['valor'], sol[9]['valor'], sol[-1]['valor'])
    out['faixa'] = (min(r['valor'] for r in rows), max(r['valor'] for r in rows))
    return out

pasta, tag = sys.argv[1], sys.argv[2]
fs = sorted(glob.glob(os.path.join(pasta, tag + '_*.csv')))
print(f"{'traço':26} {'fase':8} {'n':>4} {'cam>2mm':>7} {'camMax':>7} {'camRº':>6} {'raizmm':>6} {'hipsRº':>6} {'cabYpx':>6} {'cabXpx':>6} {'altpx':>6} {'alt>1.5':>7} {'dtMed':>6} {'dtMax':>6} {'>33ms':>5}")
gerais = []
for f in fs:
    nome = os.path.basename(f)[len(tag) + 1:-4]
    try: r = resumo(ler(f))
    except Exception as e: print(nome, 'ERRO', e); continue
    for fase in ('parado', 'arraste', 'solto'):
        if fase not in r: continue
        x = r[fase]
        print(f"{nome:26} {fase:8} {x['n']:4} {x['camSaltos']:7} {x['camMax']:7.2f} {x['camRMax']:6.2f} {x['raizMax']:6.2f} {x['hipsRMax']:6.2f} {x['headYMax']:6.2f} {x['headXMax']:6.2f} {x['altMax']:6.2f} {x['altSaltos']:7} {x['dtMed']:6.1f} {x['dtMax']:6.1f} {x['dt33']:5}")
    print(f"{'':26} bolinha×mouse máx {r['bolMouseMax']:.1f}px | vaivém {r['vaivem']} | valor×atributo máx {r['valor_atr_dif']:.3f} | faixa {r['faixa'][0]:.2f}..{r['faixa'][1]:.2f} | segurando {r['soltar'][0]:.3f} → 10 q solto {r['soltar'][1]:.3f} → fim {r['soltar'][2]:.3f}")
    gerais.append((nome, r))
print(f"\nTOTAL {len(gerais)} traços")
