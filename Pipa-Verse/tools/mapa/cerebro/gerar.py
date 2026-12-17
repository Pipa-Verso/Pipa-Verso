import os as _os
AQUI = _os.path.dirname(_os.path.abspath(__file__))
DADOS = _os.path.join(AQUI, 'dados'); _os.makedirs(DADOS, exist_ok=True)
import json, collections, math, re, os, sys
sys.setrecursionlimit(100000)
r = json.load(open(_os.path.join(DADOS, 'cena.json'), encoding='utf-8')); N = {n['id']: n for n in r}
K = collections.defaultdict(list)
for n in r: K[n['father']].append(n['id'])
mv = json.load(open(r'D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json', encoding='utf-8'))
EIX = mv['_eixos']
B = {k.replace('\ufffd', 'ç'): v for k, v in mv['_bairros_hoje'].items()}
def dseg(p, a, b):
    ax, az = a; bx, bz = b; px, pz = p
    dx, dz = bx-ax, bz-az; L = dx*dx+dz*dz
    t = 0 if L == 0 else max(0, min(1, ((px-ax)*dx+(pz-az)*dz)/L))
    return math.hypot(px-(ax+t*dx), pz-(az+t*dz))
def rua(p):
    best = (1e9, '?')
    for e in EIX:
        pts = e['pts']
        for i in range(len(pts)-1):
            d = dseg(p, pts[i], pts[i+1])
            if d < best[0]: best = (d, e['nome'])
    return best
def bairro(p):
    x, z = p
    for k, (x0, x1, z0, z1) in B.items():
        if x0 <= x <= x1 and z0 <= z <= z1: return k
    return 'Entre bairros'
def card(yaw):
    # frente do modelo: Unity yaw; +z = norte (convenção do mapa: z maior = norte)
    a = (yaw % 360)
    return ['norte', 'nordeste', 'leste', 'sudeste', 'sul', 'sudoeste', 'oeste', 'noroeste'][int(((a+22.5) % 360)//45)]
COR = {'': 'cor original do modelo', 'c1': 'coral/salmão (#e8836b)', 'c2': 'amarelo-mostarda (#f2c14e)', 'c3': 'azul-claro (#9cc9e6)', 'c4': 'verde-claro (#b8d08d)', 'c5': 'rosa (#e9a3a0)'}
rx = re.compile(r'^CasaNova_([A-Za-z0-9]+)_(\d+)_(.+?)(?:_(c\d))?$')
rxf = re.compile(r'^CasaFavela_LN_(\d+)_([A-Z])_([0-9a-f]+)$')
casas = []
def grupo(nm):
    for n in r:
        if n['name'] == nm and n['father'] and N[n['father']]['name'] == 'CasasNovas': return n['id']
for g in ['Quadras_T07', 'Vila_O12I', 'Quadras', 'LajeNova_Favela', 'Praca', 'LajeNova']:
    gid = grupo(g)
    for c in K[gid]:
        n = N[c]; m = rx.match(n['name']); mf = rxf.match(n['name'])
        p = (n['pos'][0], n['pos'][2])
        d, ru = rua(p)
        if m: modelo, cor = m.group(3), m.group(4) or ''
        elif mf: modelo, cor = 'Favela_tipo_' + mf.group(2), '#' + mf.group(3)
        else: modelo, cor = n['name'], ''
        casas.append(dict(id=n['name'], grupo=g, modelo=modelo, cor=COR.get(cor, cor), x=p[0], z=p[1], y=n['pos'][1], yaw=n['yaw'],
                          bairro=bairro(p), rua=ru, drua=round(d, 1), ativo=n['act']))
json.dump(casas, open(_os.path.join(DADOS, 'casas.json'), 'w', encoding='utf-8'), ensure_ascii=False)
print(len(casas)); print(collections.Counter(c['bairro'] for c in casas)); print(collections.Counter(c['modelo'] for c in casas).most_common(30))
# dump por bairro de todos os nós "relevantes" (exclui folhas de detalhe repetidas)
os.makedirs(_os.path.join(DADOS, 'por_bairro'), exist_ok=True)
out = collections.defaultdict(list)
skip_roots = {'CasasNovas', 'EscadasLaje', 'EscadasFerro', 'RedeEletrica', 'FaunaCidade', 'Fundo_lago', 'Grind_Cidade'}
def walk(k, path):
    n = N[k]; pth = path + '/' + n['name']
    if n['name'] in skip_roots: return
    if len(K[k]) > 0 or True:
        p = (n['pos'][0], n['pos'][2])
        out[bairro(p)].append(f"{pth} | pos=({n['pos'][0]:.1f},{n['pos'][1]:.1f},{n['pos'][2]:.1f}) yaw={n['yaw']} filhos={len(K[k])}{'' if n['act'] else ' INATIVO'}")
    if len(K[k]) > 60 and all(len(K[c]) == 0 for c in K[k][:60]):
        names = collections.Counter(re.sub(r'[\d_.()]+$', '', N[c]['name']) for c in K[k])
        out['_resumos'].append(pth + ' -> ' + ', '.join(f'{a}×{b}' for a, b in names.most_common(40)))
        return
    for c in K[k]: walk(c, pth)
for k in K[None]: walk(k, '')
for b, L in out.items():
    open(_os.path.join(DADOS, 'por_bairro', b.replace(' ', '_') + '.txt'), 'w', encoding='utf-8').write('\n'.join(L))
    print(b, len(L))
json.dump(EIX, open(_os.path.join(DADOS, 'eixos.json'), 'w', encoding='utf-8'), ensure_ascii=False)
