import json,sys
sys.stdout.reconfigure(encoding='utf-8')
def pe(r,l):
    v=[x for x in (r[l+'_folga_shape_mm'],r.get(l+'_real_mm')) if x is not None]; return min(v) if v else None
def fg(r): return min(r['pe_pe_mm'],r['perna_perna_mm'])
def mc(r): return sum(v[1] for v in r['membro_corpo'].values())
for nome in sys.argv[1:]:
    for tag in ('antes','depois'):
        try: M=json.load(open(f'medidas/{tag}_{nome}.json'))
        except Exception: continue
        print(nome,tag,'| folga min',min(fg(r) for r in M),'q<15:',[r['q'] for r in M if fg(r)<15][:12],'| dentro pernas',sum(max(r['pe_pe_dentro'],r['perna_perna_dentro']) for r in M),'| membro×corpo',sum(mc(r) for r in M),[ (r['q'],r['membro_corpo']) for r in M if r['membro_corpo']][:4],'| braço×perna dentro',sum(r['braco_perna_dentro'] for r in M),'min',min(r['braco_perna_mm'] for r in M),
          '| bio fora',sum(len(r['bio_fora']) for r in M),'| tor',max(max(abs(v) for v in r['tor'].values()) for r in M),'| x shape/rodas',sum(sum(r['corpo_x_shape'].values())+sum(r['corpo_x_rodas'].values()) for r in M),
          '| pen shape',max(max(r['L_pen_shape_mm'],r['R_pen_shape_mm']) for r in M),'pen chão',max(max(r['L_pen_chao_mm'],r['R_pen_chao_mm']) for r in M))
        if tag=='depois':
            print('   E×shape:',[pe(r,'L') for r in M]); print('   D×shape:',[pe(r,'R') for r in M]); print('   D zmin:',[r['R_zmin_mm'] for r in M])
