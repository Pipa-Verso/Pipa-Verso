# O12G — lista exata (só leitura do disco) de árvores/palmeiras e postes que ficam DENTRO da pegada final dos prédios novos
# (pegada inteira com marquise/sacada; os 9 encolhidos já com a medida nova). Árvore/palmeira: sai. Poste: vai para fora do
# prédio, no ponto mais perto (borda + 0,8 m) — conferir a calçada por raio no Unity e religar os fios na troca.
import pickle, json, math, struct
import numpy as np
exec(open('divisas.py', encoding='utf-8').read().split('# cruzamentos')[0])   # reaproveita alvos (árvores, postes, etc.)
P = json.load(open('predios_params.json', encoding='utf-8')); E = json.load(open('encolher.json', encoding='utf-8'))
caixas = {}
for k, o in O.items():
    n = o['nome']
    if not (n.startswith('LP_') and o['cols'] and '/LOD0' not in o['caminho']): continue
    nome = n[3:]
    if nome not in P: continue
    M = o['M']; rot = math.degrees(math.atan2(M[0, 2], M[2, 2])) % 360; r90 = round(rot / 90) % 2 == 1
    p = P[nome]; W, D = (p['D'], p['W']) if r90 else (p['W'], p['D'])
    c = E[nome]['centro_mundo'] if nome in E else [M[0, 3], M[1, 3], M[2, 3]]
    caixas[nome] = (c[0] - W / 2, c[0] + W / 2, c[2] - D / 2, c[2] + D / 2, p['H'])
lista = []
for an, (alo, ahi, tipo, onde) in alvos.items():
    if tipo not in ('arvore', 'poste_rede', 'poste_centro'): continue
    for nome, (x0, x1, z0, z1, H) in caixas.items():
        ix = min(x1, ahi[0]) - max(x0, alo[0]); iz = min(z1, ahi[2]) - max(z0, alo[2])
        if ix > 0.02 and iz > 0.02:
            cx, cz = (alo[0] + ahi[0]) / 2, (alo[2] + ahi[2]) / 2
            item = dict(objeto=onde, tipo=tipo, posicao=[round(float(cx), 2), round(float(alo[1]), 2), round(float(cz), 2)], predio='LP_' + nome)
            borda = min(cx - x0, x1 - cx, cz - z0, z1 - cz)
            item['onde'] = 'dentro do corpo do prédio' if borda > 1.5 else 'na faixa da marquise/sacada (até 1,5 m da borda da pegada)'
            item['dist_borda_m'] = round(float(borda), 2)
            if tipo == 'arvore': item['acao'] = 'APAGAR (árvore/palmeira dentro do prédio)'
            else:
                saidas = [(cx - x0, (x0 - 0.8, cz)), (x1 - cx, (x1 + 0.8, cz)), (cz - z0, (cx, z0 - 0.8)), (z1 - cz, (cx, z1 + 0.8))]
                dist, (nx, nz) = min(saidas, key=lambda s: s[0])
                item['acao'] = 'MOVER para a calçada mais perto, fora do prédio, mantendo os fios ligados'
                item['destino_proposto'] = [round(float(nx), 2), round(float(nz), 2)]; item['deslocamento_m'] = round(float(dist + 0.8), 2)
                ruim = [o2 for o2, (u0, u1, w0, w1, _) in caixas.items() if u0 - 0.3 < nx < u1 + 0.3 and w0 - 0.3 < nz < w1 + 0.3]
                if ruim: item['ATENCAO'] = 'destino cai em outro prédio: ' + ','.join(ruim)
            lista.append(item)
lista.sort(key=lambda i: (i['tipo'], i['predio']))
json.dump(lista, open('dentro_das_pegadas.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
import collections
print(collections.Counter((i['tipo'], i['onde'][:6]) for i in lista)); print([i['objeto'] for i in lista if 'ATENCAO' in i])
print(len(lista))
