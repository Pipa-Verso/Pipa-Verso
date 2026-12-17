# P01c: gera tabelas.md (antes × depois, por quadro) a partir de medidas/*.json.
import json
out = []
def fg(r): return min(r['pe_pe_mm'], r['perna_perna_mm'])
def din(r): return max(r['pe_pe_dentro'], r['perna_perna_dentro'])
def mc(r): return sum(v[1] for v in r['membro_corpo'].values())
def f(v): return '>300' if v > 300 else f'{v:.1f}'
def pe(r, l):
    if not r[l + '_no_shape'] and r.get(l + '_real_mm') is None: return 'fora'
    v = [x for x in (r[l + '_folga_shape_mm'], r.get(l + '_real_mm')) if x is not None]
    return f'{min(v):.1f}' if v else 'fora'
for nome, tit in (('xl_remar', 'Laço `xl_remar` (42 quadros)'), ('xl_remar_entra', 'Entrada `xl_remar_entra` (15 quadros)'), ('xl_remar_sai', 'Saída `xl_remar_sai` (21 quadros)'), ('xl_andar', 'Andar `xl_andar` (300 quadros)')):
    A = json.load(open(f'medidas/antes_{nome}.json')); D = json.load(open(f'medidas/depois_{nome}.json'))
    out.append(f'\n### {tit}\n')
    out.append('| q | folga pernas mm (vért. dentro) antes → depois | membro×corpo (vért.) antes → depois | braço×perna mm (vért. dentro) antes → depois | tênis E × shape mm antes → depois | tênis D × shape mm antes → depois | tênis (pior dos dois): dentro do shape / do chão mm antes → depois | tênis D altura mín. (z) mm antes → depois | biomecânica fora | torção máx ° antes → depois |')
    out.append('|---|---|---|---|---|---|---|---|---|---|')
    for a, d in zip(A, D):
        out.append(f"| {a['q']} | {f(fg(a))} ({din(a)}) → {f(fg(d))} ({din(d)}) | {mc(a)} → {mc(d)} | {a['braco_perna_mm']} ({a['braco_perna_dentro']}) → {d['braco_perna_mm']} ({d['braco_perna_dentro']}) | {pe(a, 'L')} → {pe(d, 'L')} | {pe(a, 'R')} → {pe(d, 'R')} | {max(a['R_pen_shape_mm'], a['L_pen_shape_mm'])}/{max(a['R_pen_chao_mm'], a['L_pen_chao_mm'])} → {max(d['R_pen_shape_mm'], d['L_pen_shape_mm'])}/{max(d['R_pen_chao_mm'], d['L_pen_chao_mm'])} | {a['R_zmin_mm']} → {d['R_zmin_mm']} | {len(a['bio_fora'])} → {len(d['bio_fora'])} | {max(abs(v) for v in a['tor'].values())} → {max(abs(v) for v in d['tor'].values())} |")
    out.append(f"\nResumo: pior folga das pernas **{min(fg(a) for a in A)} → {min(fg(d) for d in D)} mm**; quadros com folga < 15 mm: **{sum(1 for a in A if fg(a) < 15)} → {sum(1 for d in D if fg(d) < 15)}**; vértices dentro (pernas): {sum(din(a) for a in A)} → {sum(din(d) for d in D)}; membro×corpo: {sum(mc(a) for a in A)} → {sum(mc(d) for d in D)}; braço×perna: {sum(a['braco_perna_dentro'] for a in A)} → {sum(d['braco_perna_dentro'] for d in D)} vértices dentro, pior {min(a['braco_perna_mm'] for a in A)} → {min(d['braco_perna_mm'] for d in D)} mm; torção máx {max(max(abs(v) for v in a['tor'].values()) for a in A)} → {max(max(abs(v) for v in d['tor'].values()) for d in D)}°; biomecânica fora {sum(len(a['bio_fora']) for a in A)} → {sum(len(d['bio_fora']) for d in D)}.")
open('tabelas.md', 'w', encoding='utf-8').write('\n'.join(out) + '\n')
print('ok', len(out))
