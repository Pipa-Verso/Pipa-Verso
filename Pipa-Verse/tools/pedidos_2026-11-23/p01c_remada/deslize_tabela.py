# P01c: tabela aprovado × v2 do movimento de cada pé em relação ao shape na SAÍDA, quadro a quadro (mm por quadro, no plano do
# shape), a partir de medidas/antes_xl_remar_sai.json e medidas/depois_xl_remar_sai.json. Marca "ar" quando o tênis está a mais de
# 1 mm do shape (v2). Saída: deslize_tabela.md
import json, io, sys
NOME = sys.argv[1] if len(sys.argv) > 1 else 'xl_remar_sai'; PASSO = int(sys.argv[2]) if len(sys.argv) > 2 else 1
A = json.load(open(f'medidas/antes_{NOME}.json')); D = json.load(open(f'medidas/depois_{NOME}.json'))
def d(M, f, o): a, b = M[f - 1]['pos'][o], M[f]['pos'][o]; return ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** .5 * 1000
v = lambda x: f"{x:.1f}".replace('.', ',')
o = ['| Quadro | Tornozelo D: aprovado → v2 | Ponta D: aprovado → v2 | Tênis D × shape v2 (mm) | Tornozelo E: aprovado → v2 | Ponta E: aprovado → v2 | Tênis E × shape v2 (mm) |', '|---|---|---|---|---|---|---|']
pior = []; tot = {k: [0.0, 0.0] for k in ('RightFoot', 'RightToeBase', 'LeftFoot', 'LeftToeBase')}
for f in range(1, min(len(A), len(D))):
    cel = [str(f)]
    for l, ossos in (('R', ('RightFoot', 'RightToeBase')), ('L', ('LeftFoot', 'LeftToeBase'))):
        mm = D[f][l + '_real_mm']; ar = mm is None or mm > 1.0 or (D[f - 1][l + '_real_mm'] is None or D[f - 1][l + '_real_mm'] > 1.0)
        for k in ossos:
            a, b = d(A, f, k), d(D, f, k); tot[k][0] += a
            if not ar:
                tot[k][1] += b
                if b > a + 0.5: pior.append((f, k, round(a, 1), round(b, 1)))
            cel.append(f"{v(a)} → {'no ar' if ar else v(b)}")
        cel.append('fora' if mm is None else v(mm))
    if PASSO == 1 or f % PASSO == 0: o.append('| ' + ' | '.join(cel) + ' |')
o.append('| **soma** | ' + ' | '.join(f"{v(tot[k][0])} → {v(tot[k][1])} (em contato)" + (' | ' if k in ('RightToeBase',) else '') for k in ('RightFoot', 'RightToeBase')) + ' | ' + ' | '.join(f"{v(tot[k][0])} → {v(tot[k][1])} (em contato)" for k in ('LeftFoot', 'LeftToeBase')) + ' | |')
io.open(f'deslize_{NOME}.md', 'w', encoding='utf-8').write('\n'.join(o) + '\n')
print('\n'.join(o)); print("quadros em que a v2 em contato anda mais que o aprovado (quadro, osso, aprovado, v2):", pior)
