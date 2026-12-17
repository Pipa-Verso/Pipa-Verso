# P01d: resumo (fora do Blender) das medidas COM TÊNIS das 38 ações _APROVADA que vão ao jogo → resumo_38.md / resumo_38.json
import json, glob, os, io, sys
sys.stdout.reconfigure(encoding='utf-8')
def pe(r, l):
    v = [x for x in (r[l + '_folga_shape_mm'], r.get(l + '_real_mm')) if x is not None]; return min(v) if v else None
res = {}; lin = ["| Ação | q | tênis dentro do shape (mm) | triângulos cruzando shape/rodas | tênis×tênis/perna×perna: pior mm (vért. dentro) | tênis dentro do chão (mm) | membro×corpo (vért.) | mão/braço×pernas: pior mm (vért.) | mão×shape mín. mm | biomecânica fora | torção máx ° | precisa de v2 |", "|---|---|---|---|---|---|---|---|---|---|---|---|"]
for f in sorted(glob.glob('medidas/antes_*.json')):
    n = os.path.basename(f)[6:-5]; M = json.load(open(f))
    d = dict(q=len(M), pen=max(max(r['L_pen_shape_mm'], r['R_pen_shape_mm']) for r in M), cruza=sum(sum(r['corpo_x_shape'].values()) + sum(r['corpo_x_rodas'].values()) for r in M),
             folga=min(min(r['pe_pe_mm'], r['perna_perna_mm']) for r in M), dentro=sum(max(r['pe_pe_dentro'], r['perna_perna_dentro']) for r in M), chao=max(max(r['L_pen_chao_mm'], r['R_pen_chao_mm']) for r in M),
             mc=sum(sum(v[1] for v in r['membro_corpo'].values()) for r in M), bp=min(r['braco_perna_mm'] for r in M), bpd=sum(r['braco_perna_dentro'] for r in M),
             mao=min((r['mao_shape_mm'] for r in M if r.get('mao_shape_mm') is not None), default=None), bio=sum(len(r['bio_fora']) for r in M), tor=max(max(abs(v) for v in r['tor'].values()) for r in M))
    d['v2'] = bool(d['pen'] > 0 or d['cruza'] or d['dentro'] or d['folga'] < 15 or d['chao'] > 0 or d['mc'] or d['bpd'] or d['bio'] or d['tor'] > 36)
    res[n] = d
    lin.append(f"| `{n}_APROVADA` | {d['q']} | {d['pen']} | {d['cruza']} | {d['folga'] if d['folga'] < 300 else '>300'} ({d['dentro']}) | {d['chao']} | {d['mc']} | {d['bp']} ({d['bpd']}) | {d['mao']} | {d['bio']} | {d['tor']} | {'SIM' if d['v2'] else 'não'} |")
io.open('resumo_38.md', 'w', encoding='utf-8').write("\n".join(lin) + "\n"); json.dump(res, open('resumo_38.json', 'w'), indent=1)
print(len(res), "ações;", sum(1 for d in res.values() if d['v2']), "precisam de v2"); print("\n".join(lin[2:]))
