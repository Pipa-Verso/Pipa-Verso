# T5: resume os CSV da sonda (tools/ue/rs/t5_sonda.cs). Uso: python analisar_sonda.py <pasta_sonda> <tag>
import sys, glob, os, math, csv

def ler(arq):
    rows = []
    with open(arq, encoding='utf-8') as f:
        cab = f.readline()
        for ln in f:
            p = ln.rstrip('\n').replace(',', '.').split(';')
            if len(p) < 35: continue
            rows.append(p)
    return rows

def vec(p, i): return [float(p[i]), float(p[i+1]), float(p[i+2])]
def dist(a, b): return math.sqrt(sum((x-y)**2 for x, y in zip(a, b)))
def dang(a, b):
    return max(abs((x - y + 180) % 360 - 180) for x, y in zip(a, b))

# colunas: 0 k,1 fase,2 valor,3 ponto,4 dt,5 altura,6-8 camPos,9-11 camRot,12-14 hipsPos,15-17 hipsRot,18-20 hipsLocal,
#          21-23 headPos,24-26 headRot,27-29 raizEsc,30-32 olhoEsc,33 topo,34 quem
pasta, tag = sys.argv[1], sys.argv[2]
print(f"{'traço':28s} {'fase':8s} {'quadros':>7s} {'cam>2mm':>8s} {'camMax mm':>9s} {'alt mud':>7s} {'hipsRot>0.5g':>12s} {'hipsRotMaxg':>11s} {'topoMax mm':>10s} {'dtMax ms':>8s} {'A-C hipsLocal mm':>16s} {'raizRot>0.5g':>12s} {'headRot>0.5g':>12s}")
for arq in sorted(glob.glob(os.path.join(pasta, f"{tag}_*.csv"))):
    nome = os.path.basename(arq)[len(tag)+1:-4]
    rows = ler(arq)
    C = [r for r in rows if r[3] == 'C']
    A = {r[0]: r for r in rows if r[3] == 'A'}
    for fase in ('parado', 'arraste', 'solto'):
        cs = [r for r in C if r[1] == fase]
        if len(cs) < 2: continue
        rj = 0; hdj = 0; camj = 0; camx = 0; altm = 0; hj = 0; hx = 0; tx = 0; dtx = 0; ac = 0
        for a, b in zip(cs, cs[1:]):
            d = dist(vec(a, 6), vec(b, 6)) * 1000; camx = max(camx, d); camj += d > 2
            altm += abs(float(a[5]) - float(b[5])) > 1e-5
            h = dang(vec(a, 15), vec(b, 15)); hx = max(hx, h); hj += h > 0.5
            tx = max(tx, abs(float(a[33]) - float(b[33])) * 1000)
            dtx = max(dtx, float(b[4]))
            if len(a) > 40: rj += dang(vec(a, 38), vec(b, 38)) > 0.5
            hdj += dang(vec(a, 24), vec(b, 24)) > 0.5
        for r in cs:
            if r[0] in A: ac = max(ac, dist(vec(A[r[0]], 18), vec(r, 18)) * 1000)
        print(f"{nome:28s} {fase:8s} {len(cs):7d} {camj:8d} {camx:9.2f} {altm:7d} {hj:12d} {hx:11.3f} {tx:10.2f} {dtx:8.2f} {ac:16.2f} {rj:12d} {hdj:12d}")
