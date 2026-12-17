import os as _os
AQUI = _os.path.dirname(_os.path.abspath(__file__))
DADOS = _os.path.join(AQUI, 'dados'); _os.makedirs(DADOS, exist_ok=True)
import json, collections, math
T = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/'
nm = {d['faixa']: d['rua'] for d in json.load(open(T + 'nomes_ruas.json', encoding='utf-8'))['nomes']}
rede = json.load(open(T + 'rede_trafego.json', encoding='utf-8'))
PTS = []
for f in rede['faixas']:
    if f['id'] in nm:
        for p in f['pts']: PTS.append((p[0], p[1], nm[f['id']]))
cell = collections.defaultdict(list)
for x, z, n in PTS: cell[(int(x//20), int(z//20))].append((x, z, n))
def nome_jogo(x, z, raio=40):
    best = (1e9, None)
    cx, cz = int(x//20), int(z//20)
    for i in range(-2, 3):
        for j in range(-2, 3):
            for px, pz, n in cell[(cx+i, cz+j)]:
                d = math.hypot(px-x, pz-z)
                if d < best[0]: best = (d, n)
    return best[1] if best[0] <= raio else None
def nome_eixo(e):
    c = collections.Counter()
    for p in e['pts']:
        n = nome_jogo(p[0], p[1], 12)
        if n: c[n] += 1
    return c.most_common(1)[0][0] if c else None
