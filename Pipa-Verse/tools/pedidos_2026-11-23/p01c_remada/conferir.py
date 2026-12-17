# P01c: confere os critérios finais das quatro ações v2 (avatar calçado) a partir de medidas/depois_*.json; imprime PASSA/FALHA.
import json, sys
sys.stdout.reconfigure(encoding='utf-8')
def pe(r, l):
    v = [x for x in (r[l + '_folga_shape_mm'], r.get(l + '_real_mm')) if x is not None]; return min(v) if v else None
def fg(r): return min(r['pe_pe_mm'], r['perna_perna_mm'])
def mc(r): return sum(v[1] for v in r['membro_corpo'].values())
def acel(M, o): 
    ps = [x['pos'][o] for x in M]; return [round(sum((ps[f + 1][k] - 2 * ps[f][k] + ps[f - 1][k]) ** 2 for k in range(3)) ** .5 * 100, 1) for f in range(1, len(ps) - 1)]
# 24/11: na saída o pé direito freia NO AR nos quadros 1–5 e pousa no q6 (saida_ajuste.py); o esquerdo dá o passo no ar nos q14–16.
APOIO = {'xl_remar': {'L': range(42), 'R': []}, 'xl_remar_entra': {'L': range(15), 'R': [0, 1]}, 'xl_remar_sai': {'L': list(range(0, 14)) + [17, 18, 19, 20], 'R': [0] + list(range(6, 21))}, 'xl_andar': {'L': range(300), 'R': range(300)}}
res = {}
for nome in ('xl_remar', 'xl_remar_entra', 'xl_remar_sai', 'xl_andar'):
    A = json.load(open(f'medidas/antes_{nome}.json')); D = json.load(open(f'medidas/depois_{nome}.json')); r = {}
    for tag, M in (('antes', A), ('depois', D)):
        ap = [pe(x, l) for l in 'LR' for x in M if x['q'] in APOIO[nome][l] and pe(x, l) is not None]
        r[tag] = dict(folga=min(fg(x) for x in M), q15=sum(1 for x in M if fg(x) < 15), dentro=sum(max(x['pe_pe_dentro'], x['perna_perna_dentro']) for x in M), mc=sum(mc(x) for x in M),
                      bp=sum(x['braco_perna_dentro'] for x in M), bpmm=min(x['braco_perna_mm'] for x in M), bio=sum(len(x['bio_fora']) for x in M), tor=max(max(abs(v) for v in x['tor'].values()) for x in M),
                      cruza=sum(sum(x['corpo_x_shape'].values()) + sum(x['corpo_x_rodas'].values()) for x in M), pens=max(max(x['L_pen_shape_mm'], x['R_pen_shape_mm']) for x in M), penc=max(max(x['L_pen_chao_mm'], x['R_pen_chao_mm']) for x in M),
                      apoio=max(ap), apoio_min=min(ap), torn=(min(min(x['bio']['Left_tornozelo'], x['bio']['Right_tornozelo']) for x in M), max(max(x['bio']['Left_tornozelo'], x['bio']['Right_tornozelo']) for x in M)),
                      laco=round(max(sum((a - b) ** 2 for a, b in zip(M[0]['pos'][o], M[-1]['pos'][o])) ** .5 for o in M[0]['pos']) * 1000, 2),
                      acel={o: max(acel(M, o)) for o in ('RightFoot', 'RightToeBase', 'LeftFoot', 'LeftLeg', 'RightLeg', 'LeftHand', 'RightHand')})
        if nome == 'xl_remar': r[tag]['chao'] = [x['R_zmin_mm'] for x in M[9:15]]; r[tag]['pulo'] = [acel(M, 'RightFoot')[i] for i in (31, 32, 37, 38)]
    d = r['depois']; ok = d['folga'] >= 15 and d['dentro'] == 0 and d['mc'] == 0 and d['bp'] == 0 and d['bio'] == 0 and d['tor'] <= 36 and d['cruza'] == 0 and d['pens'] == 0 and d['penc'] == 0 and d['apoio'] <= 1.0 and d['torn'][0] >= -20
    if nome == 'xl_remar': ok = ok and max(d['chao']) <= 8 and min(d['chao']) >= 0
    # 24/11 (decisão final do coordenador): arrasto dos pés e aceleração NÃO PIORES que no clipe aprovado.
    #   arrasto: em cada quadro em que o tênis da v2 está em contato (≤ 1 mm do shape neste quadro e no anterior), o tornozelo e a
    #   bola do pé andam, em relação ao shape, no máximo o que andam no aprovado + 1 mm; no total, no máximo o total do aprovado + 3 mm.
    #   aceleração: cada osso ≤ o maior entre o pico do aprovado e 5,4 cm/q² (pico do laço).
    MA = A; MD = D; cmp_ = {}; pior = []
    for l, pe_, pt_ in (('L', 'LeftFoot', 'LeftToeBase'), ('R', 'RightFoot', 'RightToeBase')):
        for o in (pe_, pt_):
            ta = 0.0; tv = 0.0; mx = -99.0
            for i in range(1, min(len(MA), len(MD))):
                pa0, pa1 = MA[i - 1]['pos'][o], MA[i]['pos'][o]; pv0, pv1 = MD[i - 1]['pos'][o], MD[i]['pos'][o]
                a_ = ((pa1[0] - pa0[0]) ** 2 + (pa1[1] - pa0[1]) ** 2) ** .5 * 1000; v_ = ((pv1[0] - pv0[0]) ** 2 + (pv1[1] - pv0[1]) ** 2) ** .5 * 1000; ta += a_
                c0, c1 = MD[i - 1][l + '_real_mm'], MD[i][l + '_real_mm']
                if c0 is None or c1 is None or c0 > 1.0 or c1 > 1.0: continue
                tv += v_; mx = max(mx, v_ - a_)
                if v_ > a_ + 1.0: pior.append((MD[i]['q'], o, round(a_, 1), round(v_, 1)))
            cmp_[o] = dict(total_aprovado=round(ta, 1), total_v2_em_contato=round(tv, 1), maior_diferenca_por_quadro=round(mx, 1))
    lim = {o: max(r['antes']['acel'][o], 5.4) for o in d['acel']}; ac_fora = {o: (d['acel'][o], lim[o]) for o in d['acel'] if d['acel'][o] > lim[o] + 1e-9}
    d['arrasto'] = cmp_; d['arrasto_pior_que_aprovado'] = pior[:12]; d['acel_fora'] = ac_fora
    # ENTRADA — decisão do coordenador, 24/11 15:00, com a prova em prova_total_entrada.txt: prevalece a emenda 0,0 mm. Entre a pose
    # do andar (q0) e a do laço (q14) a bola do pé esquerdo está 73,18 mm afastada em linha reta sobre o shape; como esse pé é o
    # único apoio, ela tem de percorrer pelo menos isso (o aprovado somava 65,5 mm porque não emendava: saltava na troca de clipe).
    # Critério da entrada para o TOTAL da bola do pé esquerdo: ≤ mínimo geométrico + 3 mm. O resto do critério não muda.
    lim_tot = {o: cmp_[o]['total_aprovado'] + 3.0 for o in cmp_}
    if nome == 'xl_remar_entra':
        b0, b1 = MD[0]['pos']['LeftToeBase'], MD[-1]['pos']['LeftToeBase']; reta = ((b1[0] - b0[0]) ** 2 + (b1[1] - b0[1]) ** 2) ** .5 * 1000
        lim_tot['LeftToeBase'] = reta + 3.0; cmp_['LeftToeBase']['minimo_geometrico_da_emenda'] = round(reta, 2); cmp_['LeftToeBase']['limite_do_total'] = round(reta + 3.0, 2)
    d['arrasto_ok'] = (not pior) and all(cmp_[o]['total_v2_em_contato'] <= lim_tot[o] for o in cmp_); d['acel_ok'] = not ac_fora
    ok = ok and d['arrasto_ok'] and d['acel_ok']                 # 24/11: vale para as quatro ações (nenhuma v2 pior que a aprovada)
    print(nome, 'PASSA' if ok else 'FALHA'); print('  antes ', r['antes']); print('  depois', r['depois']); res[nome] = r
json.dump(res, open('conferir.json', 'w'), indent=1)
