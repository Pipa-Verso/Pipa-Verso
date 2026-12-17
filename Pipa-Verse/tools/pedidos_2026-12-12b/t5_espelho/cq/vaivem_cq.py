import sys, glob, os; sys.stdout.reconfigure(encoding="utf-8")
# vaivém (tremor) = a grandeza muda de sentido entre quadros seguidos com passo > limiar, durante o arraste
def col(L, i): return [float(r[i]) for r in L]
tot = 0
for f in sorted(glob.glob(os.path.join(sys.argv[1], sys.argv[2] + '_*.csv'))):
    L = [l.rstrip('\n').split(';') for l in open(f, encoding='utf-8')][1:]
    A = [r for r in L if r[1] in ('arraste', 'aperta', 'segura', 'solto')]
    res = []
    for nome, i, lim in (('camY', 8, 0.0005), ('camZ', 9, 0.0005), ('cabeçaY_px', 35, 0.5), ('altura_px', None, 0.5)):
        v = [float(r[35]) - float(r[38]) for r in A] if i is None else col(A, i)
        d = [b - a for a, b in zip(v, v[1:])]
        n = sum(1 for a, b in zip(d, d[1:]) if abs(a) > lim and abs(b) > lim and a * b < 0)
        res.append(f"{nome}={n}"); tot += n
    print(f"{os.path.basename(f)[len(sys.argv[2])+1:-4]:26} vaivéns: " + " ".join(res))
print("TOTAL vaivéns", tot)
