# 11/12/2026 (pedido 11/12, item 7; CQ: "gerar de novo põe as placas de volta na rua"): o arquivo do jogo
# (Resources/GTA4/placas_transito.json) é a FONTE das posições — foi corrigido no Unity (placas fora do asfalto, medidas na malha).
# Este script reescreve placas_plano.json a partir dele (código, valor do R-19, posição, giro; nome e motivo do plano antigo, pela
# placa do mesmo código mais perto), para que montar_json_unity.py gere de novo exatamente o arquivo do jogo.
import json, os, math
B = os.path.dirname(os.path.abspath(__file__))
JOGO = os.path.join(B, '..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Resources', 'GTA4', 'placas_transito.json')
jogo = json.load(open(JOGO, encoding='utf-8'))['placas']
antigo = json.load(open(os.path.join(B, 'placas_plano.json'), encoding='utf-8'))['placas']
livres = list(range(len(antigo)))
novo = []
for j in jogo:
    cod, valor = (('R-19', int(j['codigo'].split('_')[1])) if j['codigo'].startswith('R-19_') else (j['codigo'], None))
    melhor, dm = None, 1e9
    for i in livres:
        a = antigo[i]
        if a['codigo'] != cod or (valor is not None and a.get('valor') != valor): continue
        d = math.hypot(a['pos'][0] - j['pos'][0], a['pos'][1] - j['pos'][1])
        if d < dm: melhor, dm = i, d
    e = {'codigo': cod}
    if melhor is not None and dm < 30: livres.remove(melhor); e.update({k: v for k, v in antigo[melhor].items() if k not in ('codigo', 'pos', 'yaw')})
    if valor is not None: e['valor'] = valor
    e['pos'] = [round(j['pos'][0], 2), round(j['pos'][1], 2)]; e['yaw'] = j['yaw']
    novo.append(e)
json.dump({'placas': novo}, open(os.path.join(B, 'placas_plano.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(novo), 'placas no plano (do jogo);', len(livres), 'do plano antigo não estão no jogo')
