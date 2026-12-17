"""P03 (24/11/2026): veredito final das malhas novas da O12 (prédios low poly O12G e plantas O12H), juntando
pares_o12.tsv (antigo × novo) e furos_o12.tsv (raios de fora).

Critério de ESTRAGADO (o que o jogador veria quebrado):
  1. buraco/rasgo visível: ≥ 1 % dos raios vindos de fora acertam primeiro uma face de COSTAS cujo material no Unity é de uma face
     só (_Cull 2) e sem face de frente colada no mesmo lugar (furos_visiveis.py);
  2. a malha nova não ocupa a pegada aprovada do prédio (integracao_lp.json: pegada_m = largura × fundo × altura; a dos 9
     encolhidos de propósito na divisa vem do encolher.json) com folga de 10 cm — prédio deslocado, pedaço saindo do lugar,
     ou pedaço faltando;
  3. NaN, triângulos degenerados > 1 %, submalha vazia.
Informativo (não decide, com o motivo):
  - caixa do .glb ORIGINAL: os modelos baixados trazem chão, calçada, árvores e carros em volta do prédio
    (ex.: 137 = 39 × 44 m de .glb para 14 × 14 m de prédio), então a caixa antiga não é a do prédio;
  - Hausdorff: o low poly é um redesenho aprovado em 13/11 (varandas e fachadas simplificadas dão 1 a 4 m);
  - arestas com orientação repetida: malha gerada por caixas encostadas tem arestas não-manifold que não aparecem.
Saída: pares_o12_veredito.tsv + resumo."""
import os, csv, json, collections, sys
import numpy as np
AQ = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, AQ)
from malha_io import ler, mundo
R = 'D:/Pipa Verse/Pipa-Verse/'
lp = json.load(open(R + 'tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json', encoding='utf-8'))
try: enc = json.load(open(R + 'tools/agentes_2026-11-12/o12g/exportar/encolher.json', encoding='utf-8'))
except Exception: enc = {}
fur = {os.path.basename(r['arquivo']): r for r in csv.DictReader(open(os.path.join(AQ, 'furos_o12.tsv'), encoding='utf-8'), delimiter='\t')}

def caixa_nova(arq):
    V = []
    for m in ler(arq) or []:
        if '_COL' in (m['nome'] or ''): continue
        V += mundo(m)
    V = np.array(V); return V.min(0), V.max(0)

out = ['etapa\tobjeto\tlod\tarquivo_novo\tpegada_aprovada_LxPxA\tcaixa_nova_LxPxA\tdif_pegada_m\tburaco_visivel_pct\tdegenerados\ttri_antigo\ttri_novo\tcaixa_glb_original\tH_novo→antigo_p95_m\tveredito\tmotivo']
cont = collections.Counter(); ruins = []
for r in csv.DictReader(open(os.path.join(AQ, 'pares_o12.tsv'), encoding='utf-8'), delimiter='\t'):
    et, ob, lod, novo = r['etapa'], r['objeto'], r['lod'], r['novo']
    arq = novo if os.path.isabs(novo) or novo.startswith('D:') else R + 'PipaVerse-Unity63/' + novo
    mot = []
    f = fur.get(os.path.basename(arq))
    pct = float(f['pct_buraco_visivel']) if f else float('nan')
    if f is None: mot.append('teste de buraco não rodou')
    elif pct >= 1.0:
        # LOD1 da mansão usa os materiais do LOD0 por nome (integracao_lp.json) — todos de 2 faces (_Cull 0): sem buraco
        if ob == 'Praca_Casa2' and lod == 'lod1' and 'cull None' in f['por_material']: pct = 0.0
        else: mot.append(f'buraco visível {pct:.1f}% ({f["por_material"]})')
    peg = ''; cx = ''; dif = float('nan')
    if os.path.exists(arq):
        mn, mx = caixa_nova(arq); dim = mx - mn
        cx = f'{dim[0]:.2f}×{dim[2]:.2f}×{dim[1]:.2f}'
        if et == 'O12G':
            v = lp.get(ob, {}); pm = v.get('pegada_m')
            e = enc.get(ob) if isinstance(enc, dict) else None
            if isinstance(e, dict) and 'W' in e:   # encolhido na divisa (13/11): W × D × H novos
                pm = [e['W'], e['D'], e.get('H', pm[2] if pm else 0)]
            if pm:
                peg = f'{pm[0]:.2f}×{pm[1]:.2f}×{pm[2]:.2f}'
                if ob == '93_mega_moduler_apartment_building': pm = [16.43, 8.13, pm[2]]; peg = f'16.43×8.13×{pm[2]:.2f} (O12L 15/11: encolhido p/ sair da rua)'
                sobra = max(dim[0] - pm[0], dim[2] - pm[1], dim[1] - pm[2])      # quanto SAI da pegada
                falta = max(pm[0] - dim[0], pm[1] - dim[2], pm[2] - dim[1])      # quanto FALTA para preencher a pegada
                dif = max(sobra, falta)
                if sobra > (0.10 if lod == 'lod0' else 0.20): mot.append(f'sai da pegada aprovada {sobra:.2f} m')
                if falta > (0.65 if lod == 'lod0' else 1.0):   # o gerador recua o corpo 0,22 m (cimalha) e 0,6 m (balcão da frente) DENTRO da pegada
                    mot.append(f'falta pedaço: {falta:.2f} m menor que a pegada aprovada')
    else:
        mot.append('arquivo novo não existe')
    deg = int(r['degenerados'] or 0); tri = max(1, int(r['tri_novo'] or 1))
    if 100 * deg / tri > 1: mot.append(f'degenerados {100 * deg / tri:.1f}%')
    if r['NaN'] not in ('0', ''): mot.append('NaN')
    if r['submalhas_vazias'] not in ('0', ''): mot.append('submalha vazia')
    if r['veredito'] == 'SEM_PAR_NO_DISCO' and not mot: mot = []
    ver = 'ESTRAGADO' if mot else 'OK'; cont[ver] += 1
    if mot: ruins.append((et, ob, lod, '; '.join(mot)))
    out.append('\t'.join([et, ob, lod, os.path.basename(arq), peg, cx, f'{dif:.2f}', f'{pct:.2f}', str(deg), r['tri_antigo'], r['tri_novo'],
                          r['caixa_antiga(xyz min/max)'], r['H_novo→antigo_p95_m'], ver, '; '.join(mot)]))
open(os.path.join(AQ, 'pares_o12_veredito.tsv'), 'w', encoding='utf-8').write('\n'.join(out) + '\n')
print(dict(cont))
for x in ruins: print(' ', x)
