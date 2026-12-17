# P01c: gera os trechos numéricos do relatório (critérios, tremor, emendas) a partir de conferir.json e emendas_medidas.json
import json, io
C = json.load(open('conferir.json')); E = json.load(open('emendas_medidas.json'))
N = ('xl_remar', 'xl_remar_entra', 'xl_remar_sai', 'xl_andar'); v = lambda x: str(x).replace('.', ',')
def lin(rot, f): return '| ' + rot + ' | ' + ' | '.join(f(C[n]['antes'], C[n]['depois']) for n in N) + ' |'
o = ['| Critério | Laço (42 q) | Entrada (15 q) | Saída (21 q) | Andar (300 q) |', '|---|---|---|---|---|']
o.append(lin('Pior folga tênis×tênis / perna×perna (≥ 15 mm)', lambda a, d: f"{v(a['folga'])} → **{v(d['folga'])} mm**"))
o.append(lin('Quadros com folga < 15 mm', lambda a, d: f"{a['q15']} → **{d['q15']}**"))
o.append(lin('Vértices de uma perna/tênis dentro da outra', lambda a, d: f"{a['dentro']} → **{d['dentro']}**"))
o.append(lin('Tênis de apoio × shape, pior (≤ 1 mm)', lambda a, d: f"{'dentro' if a['apoio'] < 0 else v(a['apoio'])} → **{v(d['apoio'])} mm** (mín. {v(d['apoio_min'])})"))
o.append(lin('Tênis dentro do shape (mm)', lambda a, d: f"{v(a['pens'])} → **{v(d['pens'])}**"))
o.append(lin('Tênis dentro do chão z=0 (mm)', lambda a, d: f"{v(a['penc'])} → **{v(d['penc'])}**"))
o.append(lin('Triângulos do corpo/tênis cruzando shape ou rodas', lambda a, d: f"{a['cruza']} → **{d['cruza']}**"))
o.append(lin('Mão/braço × pernas (vértices dentro; pior folga)', lambda a, d: f"{a['bp']}; {v(a['bpmm'])} → **{d['bp']}; +{v(d['bpmm'])} mm**"))
o.append(lin('Membro × tronco / outro membro (vértices)', lambda a, d: f"{a['mc']} → **{d['mc']}**"))
o.append(lin('Biomecânica: juntas fora', lambda a, d: f"{a['bio']} → **{d['bio']}**"))
o.append(lin('Tornozelo (limite −20…35°)', lambda a, d: f"{v(a['torn'][0])}…{v(a['torn'][1])} → {v(d['torn'][0])}…{v(d['torn'][1])}"))
o.append(lin('Torção máxima (≤ 36°)', lambda a, d: f"{v(a['tor'])} → **{v(d['tor'])}°**"))
o.append('| Laço fecha (1º × último quadro) | ' + ' | '.join((f"{v(C[n]['antes']['laco'])} → {v(C[n]['depois']['laco'])} mm" if n in ('xl_remar', 'xl_andar') else 'não é laço') for n in N) + ' |')
d = C['xl_remar']['depois']; o.append(f"\nTênis que empurra × chão z=0 no laço, q9–14: **{v(min(d['chao']))}–{v(max(d['chao']))} mm acima** (pedido: ≤ 8 mm, 0 dentro). Pulo lateral do pé direito do laço (q32/33/38/39), cm/q²: {' / '.join(v(x) for x in C['xl_remar']['antes'].get('pulo', []))} → **{' / '.join(v(x) for x in d['pulo'])}**.")
o += ['', '### Tremor (maior aceleração por osso em relação ao shape, cm/quadro², antes → depois)', '| Osso | Laço | Entrada | Saída | Andar |', '|---|---|---|---|---|']
for k, r in (('RightFoot', 'Pé direito'), ('RightToeBase', 'Ponta do pé direito'), ('RightLeg', 'Joelho direito'), ('LeftLeg', 'Joelho esquerdo'), ('LeftFoot', 'Pé esquerdo'), ('LeftHand', 'Mão esquerda'), ('RightHand', 'Mão direita')):
    o.append(f'| {r} | ' + ' | '.join(f"{v(C[n]['antes']['acel'][k])} → {v(C[n]['depois']['acel'][k])}" for n in N) + ' |')
io.open('rel_criterios.md', 'w', encoding='utf-8').write('\n'.join(o) + '\n')
R = {'Hips': 'quadril', 'Spine2': 'tronco', 'Head': 'cabeça', 'LeftLeg': 'joelho E', 'RightLeg': 'joelho D', 'LeftFoot': 'tornozelo E', 'RightFoot': 'tornozelo D', 'LeftToeBase': 'ponta E', 'RightToeBase': 'ponta D', 'LeftHand': 'mão E', 'RightHand': 'mão D'}
o = ['| Emenda | Salto de pose, aprovado (mm): pés / joelhos / quadril / maior | Salto de pose, v2 (mm): todos os 11 ossos | Tranco, aprovado: maior aceleração na emenda (cm/q²) | Tranco, v2: maior aceleração na emenda (osso) / pico desse osso dentro dos dois clipes |', '|---|---|---|---|---|']
det = []
for nome in E['_v2']:
    a = E['_APROVADA'][nome]; d = E['_v2'][nome]; sa = a['salto_mm']; sd = d['salto_mm']
    pes = max(sa[k] for k in ('LeftFoot', 'RightFoot', 'LeftToeBase', 'RightToeBase')); joe = max(sa['LeftLeg'], sa['RightLeg'])
    ka = max(a['acel_cm_q2'], key=lambda k: a['acel_cm_q2'][k][0]); kd = max(d['acel_cm_q2'], key=lambda k: d['acel_cm_q2'][k][0] / max(d['acel_cm_q2'][k][1], 1e-9))
    o.append(f"| {nome} | {v(pes)} / {v(joe)} / {v(sa['Hips'])} / {v(max(sa.values()))} | **{v(max(sd.values()))}** | {v(a['acel_cm_q2'][ka][0])} ({R[ka]}) | **{v(d['acel_cm_q2'][kd][0])}** ({R[kd]}) / {v(d['acel_cm_q2'][kd][1])} |")
    acima = [R[k] for k, x in d['acel_cm_q2'].items() if x[0] > x[1]]
    det.append(f"- **{nome}** (aceleração na emenda / pico dentro dos clipes, cm/q²): " + '; '.join(f"{R[k]} {v(x[0])}/{v(x[1])}" for k, x in d['acel_cm_q2'].items()) + ('. Ossos acima do pico: ' + ', '.join(acima) if acima else '. Nenhum osso acima do pico.'))
io.open('rel_emendas.md', 'w', encoding='utf-8').write('\n'.join(o) + '\n\n' + '\n'.join(det) + '\n')
print(open('rel_criterios.md', encoding='utf-8').read()); print(open('rel_emendas.md', encoding='utf-8').read())
