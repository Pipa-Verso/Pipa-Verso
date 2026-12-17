# O12G — calcula o encolhimento "até a divisa" (LEI objetos sólidos) dos prédios que cruzam outro prédio / pista / terraço /
# prédio protegido / marquise das torres. Usa a PEGADA inteira (com marquise e sacada) em mundo: centro = raiz LP_ na cena
# gravada, giro da raiz, W x D de predios_params. Saída: encolher.json (novo W, D, centro no mundo, giro) — só leitura do disco.
import pickle, json, math
import numpy as np
d = pickle.load(open('cena_disco.pkl', 'rb')); O = d['objs']
P = json.load(open('predios_params.json', encoding='utf-8'))
DV = json.load(open('divisas.json', encoding='utf-8'))
G = 0.10            # folga até o vizinho
raiz = {o['nome']: o for o in O.values() if o['nome'].startswith('LP_') and o['cols'] and '/LOD0' not in o['caminho']}
def caixa(nome):
    o = raiz['LP_' + nome]; M = o['M']; p = P[nome]
    rot = math.degrees(math.atan2(M[0, 2], M[2, 2])) % 360; r90 = round(rot / 90) % 2 == 1
    W, D = (p['D'], p['W']) if r90 else (p['W'], p['D'])
    c = M[:3, 3]; return dict(x0=c[0] - W / 2, x1=c[0] + W / 2, z0=c[2] - D / 2, z1=c[2] + D / 2, rot=round(rot), r90=r90, y=float(c[1]))
ALVO = {  # prédio -> obstáculos fixos (tipos de divisas.json) ; pares de prédios novos tratados à parte
    '93_mega_moduler_apartment_building': ['pista'], '203_genipabu_build': ['Q4_015'], '117_kelowna_3d_residential_tower_demo_okn3d': ['terraco'],
    'Predio_Q22_073': ['marquise_torre']}
PARES = [('T31_B263', '190_building'), ('95_residential_complex_modern_apartment_bui', 'Predio_Q3_032'), ('Predio_Q10_103', '93_mega_moduler_apartment_building')]
cx = {n: caixa(n) for n in set(list(ALVO) + [a for p in PARES for a in p])}
antes = {n: dict(c) for n, c in cx.items()}
def cortar(c, a0, a1, b0, b1):
    """tira da caixa c o retângulo [a0,a1]x[b0,b1] pelo lado que mais preserva área"""
    if min(c['x1'], a1) - max(c['x0'], a0) <= 0 or min(c['z1'], b1) - max(c['z0'], b0) <= 0: return
    ops = [('x1', a0 - G), ('x0', a1 + G), ('z1', b0 - G), ('z0', b1 + G)]
    def area(k, v):
        t = dict(c); t[k] = v; return max(0, t['x1'] - t['x0']) * max(0, t['z1'] - t['z0'])
    k, v = max(ops, key=lambda kv: area(*kv)); c[k] = v
for n, tipos in ALVO.items():
    for x in DV['LP_' + n]['cruza']:
        if x['tipo'] in tipos:
            a0, a1, b0, b1 = x['alvo_xz']; cortar(cx[n], a0, a1, b0, b1)
for a, b in PARES:   # divisa = meio da faixa cruzada, no eixo de menor cruzamento
    A, B = cx[a], cx[b]
    ix = min(A['x1'], B['x1']) - max(A['x0'], B['x0']); iz = min(A['z1'], B['z1']) - max(A['z0'], B['z0'])
    if ix <= 0 or iz <= 0: continue
    if ix < iz:
        m = (max(A['x0'], B['x0']) + min(A['x1'], B['x1'])) / 2
        esq, dir_ = (A, B) if (A['x0'] + A['x1']) < (B['x0'] + B['x1']) else (B, A)
        esq['x1'] = m - G / 2; dir_['x0'] = m + G / 2
    else:
        m = (max(A['z0'], B['z0']) + min(A['z1'], B['z1'])) / 2
        bx, cm = (A, B) if (A['z0'] + A['z1']) < (B['z0'] + B['z1']) else (B, A)
        bx['z1'] = m - G / 2; cm['z0'] = m + G / 2
out = {}
for n, c in cx.items():
    a = antes[n]; wx, dz = c['x1'] - c['x0'], c['z1'] - c['z0']
    W, D = (dz, wx) if c['r90'] else (wx, dz)
    out[n] = dict(W_antes=P[n]['W'], D_antes=P[n]['D'], W=round(W, 2), D=round(D, 2), H=P[n]['H'], tipo=P[n]['tipo'],
                  centro_mundo=[round((c['x0'] + c['x1']) / 2, 3), round(c['y'], 3), round((c['z0'] + c['z1']) / 2, 3)],
                  centro_antes=[round((a['x0'] + a['x1']) / 2, 3), round(a['y'], 3), round((a['z0'] + a['z1']) / 2, 3)], rotY=c['rot'],
                  caixa_mundo_xz=[round(c['x0'], 2), round(c['x1'], 2), round(c['z0'], 2), round(c['z1'], 2)])
    print(f"{n:45s} {P[n]['W']:.1f}x{P[n]['D']:.1f} -> {W:.1f}x{D:.1f}  centro {out[n]['centro_antes']} -> {out[n]['centro_mundo']} rot {c['rot']}")
json.dump(out, open('encolher.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
