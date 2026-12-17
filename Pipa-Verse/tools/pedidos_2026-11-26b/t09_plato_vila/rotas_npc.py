# t09: procura, lendo do disco, pontos e trechos FIXOS de NPC/bicho/pedestre (json/txt de Resources) que caem no terreno das casas
# novas (retângulo de casas_t09.csv + 0,5 m). Varre todo json fora de poses/animações: listas [x,y,z] / [x,z], objetos {x,y,z}/{x,z},
# e trechos entre pontos consecutivos da mesma lista. Imprime cada achado. Uso: python -I rotas_npc.py
import os, json, csv, re, sys
RES = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources'
AQUI = os.path.dirname(os.path.abspath(__file__))
FOLGA = 0.5
casas = [dict(id=r['id'], x0=float(r['x_min']) - FOLGA, x1=float(r['x_max']) + FOLGA, z0=float(r['z_min']) - FOLGA, z1=float(r['z_max']) + FOLGA)
         for r in csv.DictReader(open(os.path.join(AQUI, 'casas_t09.csv'), encoding='utf-8'), delimiter=';')]
IGN = re.compile(r'(^|/)(pose_|bola_|skate_|bmx_|AnimacoesJogador|Basquete|FutebolPES|Manobras|Gestos|Cutscenes|t15_|.*_quadros|.*_na_mao)', re.I)

def dentro(x, z):
    return [c['id'] for c in casas if c['x0'] <= x <= c['x1'] and c['z0'] <= z <= c['z1']]

def seg_cruza(a, b, c):
    # Liang–Barsky no retângulo c
    x0, z0 = a; dx, dz = b[0] - a[0], b[1] - a[1]; t0, t1 = 0.0, 1.0
    for p, q in ((-dx, x0 - c['x0']), (dx, c['x1'] - x0), (-dz, z0 - c['z0']), (dz, c['z1'] - z0)):
        if abs(p) < 1e-12:
            if q < 0: return False
        else:
            t = q / p
            if p < 0: t0 = max(t0, t)
            else: t1 = min(t1, t)
            if t0 > t1: return False
    return True

def ponto(v):
    num = lambda e: isinstance(e, (int, float)) and not isinstance(e, bool)
    if isinstance(v, list) and len(v) in (2, 3) and all(num(e) for e in v):
        return (v[0], v[2]) if len(v) == 3 else (v[0], v[1])
    if isinstance(v, dict) and 'x' in v and 'z' in v and num(v['x']) and num(v['z']):
        return (v['x'], v['z'])
    return None

achados = []; npts = 0; nseg = 0
def andar(v, cam, arq):
    global npts, nseg
    if isinstance(v, list):
        pts = [ponto(e) for e in v]
        if len(v) and all(p is not None for p in pts) and len(pts) >= 2:
            pares = [(i, i + 1) for i in range(len(pts) - 1)]
            if cam.endswith('.p') and len(pts) >= 3: pares.append((len(pts) - 1, 0))   # rotas_calcada: rota fechada (MultidaoCidade usa i % n)
            for i, j in pares:
                nseg += 1
                for c in casas:
                    if seg_cruza(pts[i], pts[j], c): achados.append((arq, cam + '[%d-%d]' % (i, j), 'trecho', pts[i], pts[j], c['id']))
        for i, e in enumerate(v):
            p = ponto(e)
            if p is not None:
                npts += 1
                for cid in dentro(*p): achados.append((arq, cam + '[%d]' % i, 'ponto', p, None, cid))
            else: andar(e, cam + '[%d]' % i, arq)
    elif isinstance(v, dict):
        p = ponto(v)
        if p is not None:
            npts += 1
            for cid in dentro(*p): achados.append((arq, cam, 'ponto', p, None, cid))
        for k, e in v.items():
            if isinstance(e, list) and k.lower() in ('xz', 'xyz') and len(e) >= 2 and all(isinstance(q, (int, float)) for q in e):
                st = 2 if k.lower() == 'xz' else 3   # vetor achatado (povoar_pontos_calcada.json: xz = x0, z0, x1, z1, ...)
                for i in range(0, len(e) - st + 1, st):
                    npts += 1; x, z = e[i], e[i + st - 1]
                    for cid in dentro(x, z): achados.append((arq, cam + '.%s[%d]' % (k, i // st), 'ponto', (x, z), None, cid))
                continue
            if isinstance(e, (list, dict)): andar(e, cam + '.' + str(k), arq)

arqs = 0
for dp, dn, fn in os.walk(RES):
    for f in fn:
        if not f.endswith('.json'): continue
        rel = os.path.relpath(os.path.join(dp, f), RES).replace('\\', '/')
        if IGN.search(rel): continue
        try: js = json.load(open(os.path.join(dp, f), encoding='utf-8-sig'))
        except Exception as e: print('não li', rel, e); continue
        arqs += 1; andar(js, '', rel)
print('arquivos json varridos:', arqs, '| pontos:', npts, '| trechos:', nseg, '| no terreno das casas (+%.1f m):' % FOLGA, len(achados))
for a in achados: print(a)
