# 16/10/2026: planeja ONDE vai cada placa de trânsito na Reelo City, pelas regras do CTB / Manual Brasileiro de Sinalização,
# a partir da rede do trânsito (PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json, coordenadas do Unity:
# x, z; o carro anda do 1º para o último ponto de cada faixa).
# Regras:
#   R-1  Parada obrigatória   — cada aproximação com PARE (faixa pare=true), 1,5 m antes da linha.
#   R-2  Dê a preferência     — cada entrada de rotatória (faixa preferencia=true).
#   R-19 Velocidade máxima    — início de cada rua/avenida em cada sentido (faixa da direita, trecho ≥ 80 m), 15 m depois do
#                               cruzamento; valor pela classe (avenida 60, coletora 40, coletora2 50, local/mão única 30).
#   R-24a Sentido obrigatório — início de cada trecho de mão única.  R-3 Sentido proibido — fim da mão única, virado para quem
#                               tentaria entrar na contramão.
#   A-2a/A-2b Curva à esquerda/direita — 35 m antes de curva da própria faixa com desvio ≥ 45° (avenida/coletora).
#   A-32b Passagem de pedestres — nos dois sentidos da rua mais perto dos lugares de lazer/lojas (≤ 45 m da via, os dois sentidos).
# Cada placa fica na CALÇADA à direita de quem chega: do ponto na faixa anda para a direita até ficar a ≥ 3 m de qualquer
# faixa/conversão (máx. 12 m); virada para o motorista (frente da placa contra o sentido da faixa). Placas a < 4 m de outra
# do mesmo código são fundidas. Saída: tools/sinalizacao/placas_plano.json + mapa PNG.
import json, math, os, collections
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
REDE = os.path.join(RAIZ, 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Resources', 'Trafego', 'rede_trafego.json')
MANIF = os.path.join(RAIZ, 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Mundo', 'reelo_city.json')
SAIDA = os.path.join(os.path.dirname(__file__), 'placas_plano.json')
MAPA = os.path.join(os.path.dirname(__file__), 'placas_plano.png')
VEL = {'avenida': 60, 'coletora': 40, 'coletora2': 50, 'local': 30, 'mao_unica': 30}
CALCADA_MIN, CALCADA_MAX = 3.0, 12.0

d = json.load(open(REDE, encoding='utf-8'))
F, C = d['faixas'], d['conexoes']
def comp(p): return sum(math.dist(p[i], p[i + 1]) for i in range(len(p) - 1))
def ponto_em(p, s):                    # ponto e direção a s metros do início (s < 0 = do fim)
    L = comp(p); s = L + s if s < 0 else s; s = max(0.0, min(L, s)); a = 0.0
    for i in range(len(p) - 1):
        seg = math.dist(p[i], p[i + 1])
        if a + seg >= s and seg > 1e-6:
            t = (s - a) / seg; x = p[i][0] + (p[i + 1][0] - p[i][0]) * t; z = p[i][1] + (p[i + 1][1] - p[i][1]) * t
            return (x, z), ((p[i + 1][0] - p[i][0]) / seg, (p[i + 1][1] - p[i][1]) / seg)
        a += seg
    i = len(p) - 2; seg = max(1e-6, math.dist(p[i], p[i + 1]))
    return tuple(p[-1]), ((p[i + 1][0] - p[i][0]) / seg, (p[i + 1][1] - p[i][1]) / seg)

# grade de pontos das pistas (faixas + conversões), a cada ~1 m, para achar a calçada
CEL = 6.0; grade = collections.defaultdict(list)
for t in F + C:
    p = t['pts']
    for i in range(len(p) - 1):
        n = max(1, int(math.dist(p[i], p[i + 1]) / 1.0))
        for k in range(n + 1):
            x = p[i][0] + (p[i + 1][0] - p[i][0]) * k / n; z = p[i][1] + (p[i + 1][1] - p[i][1]) * k / n
            grade[(int(x // CEL), int(z // CEL))].append((x, z))
def dist_pista(x, z):
    cx, cz = int(x // CEL), int(z // CEL); m = 1e9
    for dx in (-1, 0, 1):
        for dz in (-1, 0, 1):
            for q in grade.get((cx + dx, cz + dz), ()): m = min(m, math.hypot(q[0] - x, q[1] - z))
    return m

def na_calcada(pos, dirv):
    rx, rz = dirv[1], -dirv[0]          # direita de quem anda em dirv (x para a direita, z para a frente)
    for k in range(0, int(CALCADA_MAX / 0.5) + 1):
        x = pos[0] + rx * k * 0.5; z = pos[1] + rz * k * 0.5
        if k * 0.5 >= 1.5 and dist_pista(x, z) >= CALCADA_MIN: return (round(x, 2), round(z, 2))
    return None

placas = []; descartes = collections.Counter()
def por(codigo, nome, pos, dirv, motivo, extra=None):
    q = na_calcada(pos, dirv)
    if q is None: descartes[codigo] += 1; return
    yaw = math.degrees(math.atan2(-dirv[0], -dirv[1]))   # frente da placa (−Y do modelo → no Unity +Z local) virada para o motorista
    e = {'codigo': codigo, 'nome': nome, 'pos': [q[0], q[1]], 'yaw': round(yaw, 1), 'motivo': motivo}
    if extra: e.update(extra)
    placas.append(e)

# direita do sentido: só a faixa mais à direita de cada aproximação (lado 0) — e uma placa por aproximação
vistos = set()
for f in F:
    p = f['pts']; L = comp(p)
    if L < 3: continue
    _, dfim = ponto_em(p, -0.1)
    chave = (f['no_fim'], round(math.degrees(math.atan2(dfim[1], dfim[0])) / 20))
    if f['pare'] and f['no_fim'] is not None and ('R-1',) + chave not in vistos:
        vistos.add(('R-1',) + chave); pos, dv = ponto_em(p, -1.5); por('R-1', 'Parada obrigatória', pos, dv, f"PARE no cruzamento {f['no_fim']}")
    if f['preferencia'] and f['no_fim'] is not None and ('R-2',) + chave not in vistos:
        vistos.add(('R-2',) + chave); pos, dv = ponto_em(p, -1.5); por('R-2', 'Dê a preferência', pos, dv, f"entrada da rotatória {f['no_fim']}")
    if f['lado'] == 0 and L >= 80:
        _, dini = ponto_em(p, 0.1)
        ch = ('R-19', f['no_ini'], round(math.degrees(math.atan2(dini[1], dini[0])) / 20))
        if ch not in vistos:
            vistos.add(ch); pos, dv = ponto_em(p, 15); v = VEL.get(f['classe'], 30)
            por('R-19', f'Velocidade máxima {v} km/h', pos, dv, f"início da faixa {f['id']} ({f['classe']})", {'valor': v})
    if f['classe'] == 'mao_unica':
        # R-24a fica virada para quem passa na TRANSVERSAL (olhando para a esquerda do sentido da mão única): para esse
        # observador o fluxo corre para a direita dele → R-24a "à direita"
        pos, dv = ponto_em(p, 6); n0 = len(placas)
        por('R-24a_dir', 'Sentido de circulação da via (à direita)', pos, dv, f"início da mão única {f['id']}")
        if len(placas) > n0:
            v = (-dv[1], dv[0]); placas[-1]['yaw'] = round(math.degrees(math.atan2(-v[0], -v[1])), 1)
        pos, dv = ponto_em(p, -2); por('R-3', 'Sentido proibido', pos, (-dv[0], -dv[1]), f"fim da mão única {f['id']} (contramão)")
    if f['classe'] in ('avenida', 'coletora', 'coletora2') and f['lado'] == 0 and len(p) >= 3:
        # curva da própria faixa: desvio acumulado ≥ 45° em ≤ 40 m
        s_acum = 0.0; ang0 = None
        for i in range(len(p) - 1):
            seg = math.dist(p[i], p[i + 1])
            if seg < 1e-6: continue
            a = math.atan2(p[i + 1][1] - p[i][1], p[i + 1][0] - p[i][0])
            if ang0 is None: ang0, s0 = a, s_acum
            desvio = math.degrees(math.atan2(math.sin(a - ang0), math.cos(a - ang0)))
            if s_acum - s0 > 40: ang0, s0 = a, s_acum; desvio = 0
            if abs(desvio) >= 45:
                lado = 'esquerda' if desvio > 0 else 'direita'
                sp = max(0.0, s0 - 35); pos, dv = ponto_em(p, sp)
                por('A-2a' if lado == 'esquerda' else 'A-2b', f'Curva à {lado}', pos, dv, f"curva na faixa {f['id']}")
                break
            s_acum += seg

# pedestres perto dos lugares de lazer e lojas do mapa (x do manifesto = −x do Unity)
pois = json.load(open(MANIF, encoding='utf-8'))['pontos']['pois']
for poi in pois:
    if poi['tipo'] not in ('lazer', 'loja'): continue
    px, pz = -poi['pos'][0], poi['pos'][2]
    # a faixa da direita mais perto em cada sentido (≤ 45 m): a placa avisa os dois sentidos
    por_sentido = {}
    for f in F:
        if f['lado'] != 0: continue
        for i, q in enumerate(f['pts']):
            dd = math.hypot(q[0] - px, q[1] - pz)
            if dd > 45: continue
            _, dv = ponto_em(f['pts'], -0.1); ch = round(math.degrees(math.atan2(dv[1], dv[0])) / 45)
            if ch not in por_sentido or dd < por_sentido[ch][0]: por_sentido[ch] = (dd, f, i)
    for dd, f, i in sorted(por_sentido.values(), key=lambda t: t[0])[:2]:
        s = comp(f['pts'][:i + 1]) - 25
        if s > 2: pos, dv = ponto_em(f['pts'], s); por('A-32b', 'Passagem sinalizada de pedestres', pos, dv, f"perto de {poi['name']}")

# funde repetidas (mesmo código a < 4 m)
final = []
for e in placas:
    if any(o['codigo'] == e['codigo'] and math.dist(o['pos'], e['pos']) < 4 for o in final): continue
    final.append(e)
json.dump({'placas': final}, open(SAIDA, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(final), 'placas;', dict(collections.Counter(e['codigo'] for e in final)), '| sem calçada (descartadas):', dict(descartes))

# mapa
try:
    import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
    fig, ax = plt.subplots(figsize=(16, 13))
    for t in F: ax.plot([q[0] for q in t['pts']], [q[1] for q in t['pts']], color='#bbb', lw=0.6)
    cores = {'R-1': 'red', 'R-2': 'orange', 'R-19': 'blue', 'R-24a_dir': 'green', 'R-3': 'darkred', 'A-2a': 'gold', 'A-2b': 'gold', 'A-32b': 'magenta'}
    for cod, cor in cores.items():
        xs = [e['pos'][0] for e in final if e['codigo'] == cod]; zs = [e['pos'][1] for e in final if e['codigo'] == cod]
        if xs: ax.scatter(xs, zs, s=14, c=cor, label=f'{cod} ({len(xs)})', zorder=3)
    ax.set_aspect('equal'); ax.legend(loc='upper left'); ax.set_title('Plano das placas de trânsito — Reelo City (x, z do Unity)')
    fig.savefig(MAPA, dpi=110, bbox_inches='tight'); print('mapa:', MAPA)
except Exception as ex: print('sem mapa:', ex)
