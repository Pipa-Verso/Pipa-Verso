# 08/12/2026 — planta 2D da rede elétrica nova (pedido do Eduardo): 2 postes por quadra de rua (trecho entre cruzamentos da
# rede do trânsito do jogo, Resources/Trafego/rede_trafego.json) e 5 postes dentro de Arena, Plataforma da Vila, Praça do Vento
# e Parque Solto. Fundo = foto aérea do próprio jogo (Resources/Mapa/foto_aerea.png). Coordenadas de saída = Unity (x, z).
import json, math
from PIL import Image, ImageDraw, ImageFont, ImageEnhance
A = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/'
ESC = 2                       # planta em 2× a foto
TRECHO_MIN = 25.0             # m: abaixo disso é ligação de cruzamento, não quadra
AFASTA = 1.75 + 0.8           # m do eixo da faixa da direita até o poste (meia faixa + 0,8 m da guia, na calçada)
PONTA_M = 10.0                # m da ponta da quadra até o poste (os fios seguem a rua e só cruzam no cruzamento)
CIDADE = [(15, 290), (2035, 290), (2035, 1505), (15, 1505)]   # contorno da cidade na foto (fora = mato)

foto = Image.open(A + 'Resources/Mapa/foto_aerea.png').convert('RGB'); W, H = foto.size
s = W / (235 + 1030)
def px(x, z): return (((-x) + 1030) * s * ESC, (z + 330) * s * ESC)
def unity(pxx, pyy): return (-(pxx / s - 1030), pyy / s - 330)   # pixel da FOTO (1×) -> Unity

# locais especiais: polígono (pixels da foto 1×, lidos da foto) e 5 postes dentro
def ell(cx, cy, rx, ry, angs): return [(cx + rx * math.cos(math.radians(a)), cy + ry * math.sin(math.radians(a))) for a in angs]
LOCAIS = {
    'Arena Reelo':        {'area': [(800, 395), (1335, 395), (1335, 790), (800, 790)],
                           'postes': ell(1068, 585, 228, 172, [-90, -18, 54, 126, 198])},
    'Plataforma da Vila': {'area': [(1520, 357), (1806, 357), (1806, 612), (1520, 612)],
                           'postes': [(1545, 380), (1663, 380), (1782, 380), (1782, 592), (1545, 592)]},
    'Praça do Vento':     {'area': [(180, 462), (655, 462), (655, 740), (180, 740)],
                           'postes': ell(417, 601, 220, 128, [-90, -18, 54, 126, 198])},
    'Parque Solto':       {'area': [(160, 945), (655, 945), (655, 1272), (160, 1272)],
                           'postes': [(352, 968), (400, 1035), (455, 1100), (510, 1160), (548, 1222)]},
}
def dentro(p, poly):
    x, y = p; c = False
    for i in range(len(poly)):
        x1, y1 = poly[i]; x2, y2 = poly[(i + 1) % len(poly)]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1: c = not c
    return c
def foto1(x, z): return ((-x) + 1030) * s, (z + 330) * s

d = json.load(open(A + 'Resources/Trafego/rede_trafego.json', encoding='utf-8-sig'))
nos = {n['id']: n for n in d['nos']}
def comp(pts): return sum(math.dist(pts[i], pts[i + 1]) for i in range(len(pts) - 1))
def ponto(pts, t):
    L = comp(pts) * t
    for i in range(len(pts) - 1):
        l = math.dist(pts[i], pts[i + 1])
        if L <= l or i == len(pts) - 2:
            u = 0 if l == 0 else min(1, L / l); a, b = pts[i], pts[i + 1]
            return (a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u), ((b[0] - a[0]) / (l or 1), (b[1] - a[1]) / (l or 1))
        L -= l

# trechos = faixas agrupadas pelo par de nós (sem sentido)
tr = {}
for f in d['faixas']:
    k = tuple(sorted([str(f['no_ini']), str(f['no_fim'])])); tr.setdefault(k, []).append(f)
postes, trechos, curtos, nos_locais, fora = [], [], 0, 0, 0
for k, fs in tr.items():
    # sentido de referência: a faixa mais longa; o lado dos postes = a DIREITA dela, na faixa mais à direita
    ref = max(fs, key=lambda f: comp(f['pts'])); L = comp(ref['pts'])
    mid, dirv = ponto(ref['pts'], 0.5)
    if L < TRECHO_MIN: curtos += 1; continue
    if any(dentro(foto1(*mid), v['area']) for v in LOCAIS.values()): nos_locais += 1; continue
    nrm = (dirv[1], -dirv[0])   # direita do sentido (x,z)
    mesmo = [f for f in fs if (lambda m: (m[1][0] * dirv[0] + m[1][1] * dirv[1]) > 0)(ponto(f['pts'], 0.5))]
    def lat(f): p, _ = ponto(f['pts'], 0.5); return (p[0] - mid[0]) * nrm[0] + (p[1] - mid[1]) * nrm[1]
    dir_f = max(mesmo or [ref], key=lat)
    ids = []
    Lf = comp(dir_f['pts']); ponta = min(PONTA_M, 0.2 * Lf)
    cand2 = []
    for t in (ponta / Lf, 1 - ponta / Lf):
        p, dv = ponto(dir_f['pts'], t); n2 = (dv[1], -dv[0]); q = (p[0] + n2[0] * AFASTA, p[1] + n2[1] * AFASTA)
        cand2.append(q)
    if any(not dentro(foto1(*q), CIDADE) for q in cand2): fora += 1; continue
    for t, q in zip((0, 1), cand2):
        p = q
        postes.append({'id': len(postes), 'x': round(p[0], 2), 'z': round(p[1], 2), 'trecho': '-'.join(k), 'classe': ref['classe'], 'nos': k})
        ids.append(len(postes) - 1)
    trechos.append({'nos': k, 'comprimento': round(L, 1), 'classe': ref['classe'], 'postes': ids})
for nome, v in LOCAIS.items():
    for p in v['postes']:
        x, z = unity(*p); postes.append({'id': len(postes), 'x': round(x, 2), 'z': round(z, 2), 'local': nome})

# fios: árvore mínima ligando os postes — vizinhos do mesmo trecho, de trechos que dividem um nó, e dos locais entre si/até a rua
def dist(a, b): return math.hypot(a['x'] - b['x'], a['z'] - b['z'])
cand = []
for i, a in enumerate(postes):
    for j in range(i + 1, len(postes)):
        b = postes[j]; dd = dist(a, b)
        if 'local' in a or 'local' in b:
            ok = False   # locais: corrente pela borda (abaixo)
        else:
            com = set(a['nos']) & set(b['nos']) - {'None'}
            ok = a['trecho'] == b['trecho'] or (dd <= 60 and any(math.hypot(a['x'] - nos[int(c)]['p'][0], a['z'] - nos[int(c)]['p'][1]) <= 30 and math.hypot(b['x'] - nos[int(c)]['p'][0], b['z'] - nos[int(c)]['p'][1]) <= 30 for c in com))
        if ok: cand.append((dd, i, j))
cand.sort(); pai = list(range(len(postes)))
def raiz(i):
    while pai[i] != i: pai[i] = pai[pai[i]]; i = pai[i]
    return i
fios = []
for dd, i, j in cand:
    ri, rj = raiz(i), raiz(j)
    if ri != rj: pai[ri] = rj; fios.append((i, j, round(dd, 1)))
# locais: os 5 postes em corrente pela BORDA (ordem em volta do centro, sem o maior vão) — nenhum fio sobre lago/arquibancada/barracas
for nome in LOCAIS:
    ids = [i for i, p in enumerate(postes) if p.get('local') == nome]
    cx = sum(postes[i]['x'] for i in ids) / len(ids); cz = sum(postes[i]['z'] for i in ids) / len(ids)
    ids.sort(key=lambda i: math.atan2(postes[i]['z'] - cz, postes[i]['x'] - cx))
    anel = [(dist(postes[ids[n]], postes[ids[(n + 1) % len(ids)]]), ids[n], ids[(n + 1) % len(ids)]) for n in range(len(ids))]
    anel.remove(max(anel))
    for dd, i, j in anel: pai[raiz(i)] = raiz(j); fios.append((i, j, round(dd, 1)))
# cada local: UMA entrada de fio, do poste do local mais perto de um poste de rua
for nome in LOCAIS:
    best = min(((dist(postes[i], postes[j]), i, j) for i in range(len(postes)) if postes[i].get('local') == nome for j in range(len(postes)) if 'local' not in postes[j]))
    dd, i, j = best; pai[raiz(i)] = raiz(j); fios.append((i, j, round(dd, 1)))
ligacoes = []
while len({raiz(i) for i in range(len(postes))}) > 1:
    best = None
    for i, a in enumerate(postes):
        for j in range(i + 1, len(postes)):
            if raiz(i) != raiz(j):
                dd = dist(a, postes[j])
                if best is None or dd < best[0]: best = (dd, i, j)
    dd, i, j = best; pai[raiz(i)] = raiz(j); fios.append((i, j, round(dd, 1))); ligacoes.append((i, j, round(dd, 1)))
grupos = len({raiz(i) for i in range(len(postes))})

# desenho
img = foto.resize((W * ESC, H * ESC), Image.LANCZOS); img = ImageEnhance.Brightness(ImageEnhance.Color(img).enhance(0.35)).enhance(0.75)
dr = ImageDraw.Draw(img, 'RGBA')
try:
    F = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 34); Fp = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 26); Ft = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 58)
except Exception:
    F = Fp = Ft = ImageFont.load_default()
for nome, v in LOCAIS.items():
    pts = [(x * ESC, y * ESC) for x, y in v['area']]
    dr.polygon(pts, outline=(120, 200, 255, 255), fill=(120, 200, 255, 28)); dr.line(pts + [pts[0]], fill=(120, 200, 255, 255), width=4)
    dr.text((pts[0][0] + 10, pts[0][1] + 8), nome + ' — 5 postes', font=F, fill=(160, 220, 255, 255), stroke_width=3, stroke_fill=(0, 0, 0, 255))
for i, j, dd in fios:
    a, b = postes[i], postes[j]; cor = (255, 70, 60, 255) if dd > 60 else (255, 200, 40, 235)
    dr.line([px(a['x'], a['z']), px(b['x'], b['z'])], fill=cor, width=3)
for p in postes:
    x, y = px(p['x'], p['z']); r = 9 if 'local' in p else 7
    cor = (90, 200, 255) if 'local' in p else (255, 255, 255)
    dr.ellipse([x - r, y - r, x + r, y + r], fill=cor + (255,), outline=(0, 0, 0, 255), width=3)
longos = sum(1 for f in fios if f[2] > 60)
ntr = sum(1 for p in postes if 'local' not in p); nl = len(postes) - ntr
cab = ['PLANTA DA REDE ELÉTRICA NOVA — Reelo City (08/12/2026)',
       f'{len(postes)} postes: {ntr} nas ruas ({len(trechos)} quadras × 2) + {nl} nos locais (4 × 5)   ·   {len(fios)} vãos de fio ({sum(f[2] for f in fios)/1000:.1f} km), rede {"única" if grupos == 1 else f"em {grupos} partes"}']
dr.rectangle([0, 0, img.size[0], 150], fill=(15, 18, 30, 230))
dr.text((30, 14), cab[0], font=Ft, fill=(255, 255, 255, 255)); dr.text((32, 92), cab[1], font=F, fill=(255, 215, 90, 255))
ly = img.size[1] - 210; dr.rectangle([0, ly, img.size[0], img.size[1]], fill=(15, 18, 30, 230))
leg = [((255, 255, 255), 'poste de rua — 2 por quadra (trecho entre cruzamentos), na calçada, a 10 m de cada ponta da quadra'),
       ((90, 200, 255), 'poste dentro de local (Arena, Plataforma da Vila, Praça do Vento, Parque Solto) — 5 por local'),
       ((255, 200, 40), 'fio entre postes (vão)'), ((255, 70, 60), f'vão acima de 60 m ({longos}) — quadra comprida (só 2 postes) ou travessia de avenida larga')]
for n, (c, t) in enumerate(leg):
    yy = ly + 20 + n * 46; dr.ellipse([30, yy + 6, 56, yy + 32], fill=c + (255,), outline=(0, 0, 0, 255), width=3); dr.text((72, yy), t, font=Fp, fill=(235, 235, 235, 255))
dr.text((img.size[0] - 980, ly + 20), f'Fundo: foto aérea do jogo (Resources/Mapa/foto_aerea.png).\nRuas: rede do trânsito do jogo (rede_trafego.json).\n{curtos} ligações curtas (< {TRECHO_MIN:.0f} m, dentro de cruzamentos/rotatórias) sem poste;\n{nos_locais} trechos de rua dentro dos locais ficam só com os 5 postes do local;\n{fora} saídas para fora da cidade (mato) sem poste.', font=Fp, fill=(200, 200, 200, 255))
img.save('planta_rede_eletrica_nova_0812.png')
json.dump({'postes': postes, 'fios': fios, 'trechos': trechos, 'locais': {k: [unity(*p) for p in v['postes']] for k, v in LOCAIS.items()}},
          open('planta_rede_eletrica_nova_0812.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('fora da cidade', fora, 'ligações entre partes', ligacoes); print('postes', len(postes), 'rua', ntr, 'locais', nl, 'quadras', len(trechos), 'curtos', curtos, 'em locais', nos_locais, 'fios', len(fios), 'longos>60', longos, 'maior vão', max(f[2] for f in fios), 'partes', grupos)
