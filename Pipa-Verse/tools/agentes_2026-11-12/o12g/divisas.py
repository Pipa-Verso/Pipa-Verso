# O12G — calcula, SÓ LENDO o disco, o que cruza cada prédio novo (caixa do BoxCollider na cena gravada) e quanto encolher
# até a divisa. Fontes: cena_disco.pkl (cena), .asset (m_LocalAABB), RE_Postes.glb (nós), Torre_T3/T5 e pista (medidas
# lidas no Blender: Unity x = Blender x, Unity z = Blender y). Saída: divisas.json + lista de árvores/postes.
import pickle, re, json, os, struct
import numpy as np
A = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/'
d = pickle.load(open('cena_disco.pkl', 'rb')); O = d['objs']
guid = {}
for root, ds, fs in os.walk(A + 'PipaVerse/Cenario'):
    for f in fs:
        if f.endswith('.asset.meta'):
            p = os.path.join(root, f)
            with open(p, encoding='utf-8', errors='ignore') as h: h.readline(); g = h.readline().split(':')[-1].strip()
            guid[g] = p[:-5]
aabb_cache = {}
def aabb(g, fid):
    p = guid.get(g)
    if not p: return None
    if p not in aabb_cache:
        txt = open(p, encoding='utf-8', errors='ignore').read(); dd = {}
        for m in re.finditer(r'--- !u!43 &(-?\d+)\n(.*?)(?=\n--- |\Z)', txt, re.S):
            mm = re.search(r'm_LocalAABB:\s*\n\s*m_Center: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}\s*\n\s*m_Extent: \{x: ([-\d.eE]+), y: ([-\d.eE]+), z: ([-\d.eE]+)\}', m.group(2))
            if mm: v = [float(x) for x in mm.groups()]; dd[m.group(1)] = (np.array(v[:3]), np.array(v[3:]))
        aabb_cache[p] = dd
    return aabb_cache[p].get(fid)
def caixa_mundo(M, c, e):
    pts = [M @ np.array([c[0] + sx * e[0], c[1] + sy * e[1], c[2] + sz * e[2], 1]) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    pts = np.array(pts)[:, :3]; return pts.min(0), pts.max(0)
# prédios novos: caixa do BoxCollider da raiz LP_*
lp = {}
for k, o in O.items():
    if o['nome'].startswith('LP_') and o['cols'] and o['cols'][0][0] == 65 and '/LOD0' not in o['caminho']:
        t, c, s, _, _ = o['cols'][0]
        lp[o['nome']] = caixa_mundo(o['M'], [c['x'], c['y'], c['z']], [s['x'] / 2, s['y'] / 2, s['z'] / 2]) + (o['M'],)
alvos = {}
def add(nome, lo, hi, tipo, onde): alvos[nome] = (np.array(lo), np.array(hi), tipo, onde)
for k, o in O.items():
    n = o['nome']; cam = o['caminho']
    if cam.startswith('ReeloCityBairros/Bairro_Centro/Terraco_02/') or cam.startswith('ReeloCityBairros/Bairro_Centro/Predio_Q4_015/') or n.startswith('Poste_0'):
        for t, f, g in o['malhas']:
            ab = aabb(g, f)
            if ab is not None:
                lo, hi = caixa_mundo(o['M'], ab[0], ab[1]); add(cam, lo, hi, 'terraco' if 'Terraco' in cam else 'Q4_015' if 'Q4_015' in cam else 'poste_centro', cam); break
    if re.match(r'(Arvore|Palmeira)_', n) and 'Bairro_Centro' in cam:
        p = o['M'][:3, 3]; add(cam, p - [0.5, 0, 0.5], p + [0.5, 4, 0.5], 'arvore', cam)
# torres e pista (medidas no Blender)
add('Torre_T3/Marquise_elev.001', [400.7, 4.1, 449.3], [427.1, 4.35, 479.6], 'marquise_torre', 'Elevadores_Torres/Elevador_T3/SM_Torre_T3/Marquise_elev.001')
add('Torre_T5/Marquise_elev.002', [381.46, 4.1, 432.4], [402.14, 4.35, 458.8], 'marquise_torre', 'Elevadores_Torres/Elevador_T5/SM_Torre_T5/Marquise_elev.002')
add('PF_pista_skate_centro', [419 - 16.82, 0.21, 377 - 11.82], [419 + 16.82, 7.21, 377 + 11.82], 'pista', 'Lojas_Rodas/PF_pista_skate_centro')
# postes da rede elétrica: nós do RE_Postes.glb (glTFast: x -> -x) na instância [PI]RE_Postes
with open(A + 'PipaVerse/Cenario/RedeEletrica/RE_Postes.glb', 'rb') as f:
    f.read(12); L, _ = struct.unpack('<II', f.read(8)); j = json.loads(f.read(L))
Mi = d['piw']['463533347']
for nd in j['nodes']:
    if nd.get('name', '').startswith('Poste_RE_') and 'translation' in nd:
        t = nd['translation']; p = np.array([t[0], t[1], -t[2]])   # raiz da instância girada 180° em Y na origem + glTFast (x -> -x); conferido com o OverlapBox do Unity (0509/0480/0576)
        add('RE_Postes/' + nd['name'], p[:3] - [0.15, 0, 0.15], p[:3] + [0.15, 9, 0.15], 'poste_rede', 'ReeloCityBairros/RedeEletrica/RE_Postes/' + nd['name'])
# cruzamentos
res = {}; folga = 0.05
for nome, (lo, hi, M) in lp.items():
    for an, (alo, ahi, tipo, onde) in alvos.items():
        ix = min(hi[0], ahi[0]) - max(lo[0], alo[0]); iz = min(hi[2], ahi[2]) - max(lo[2], alo[2]); iy = min(hi[1], ahi[1]) - max(lo[1], alo[1])
        if ix > 0.02 and iz > 0.02 and iy > 0.02:
            res.setdefault(nome, []).append(dict(alvo=an, tipo=tipo, onde=onde, ix=round(ix, 2), iz=round(iz, 2), alvo_xz=[round(float(alo[0]), 2), round(float(ahi[0]), 2), round(float(alo[2]), 2), round(float(ahi[2]), 2)],
                                                 centro=[round(float((alo[0] + ahi[0]) / 2), 2), round(float(alo[1]), 2), round(float((alo[2] + ahi[2]) / 2), 2)]))
# prédio x prédio
nomes = list(lp)
for i in range(len(nomes)):
    for k in range(i + 1, len(nomes)):
        a, b = lp[nomes[i]], lp[nomes[k]]
        ix = min(a[1][0], b[1][0]) - max(a[0][0], b[0][0]); iz = min(a[1][2], b[1][2]) - max(a[0][2], b[0][2])
        if ix > 0.02 and iz > 0.02:
            for x, y in ((nomes[i], nomes[k]), (nomes[k], nomes[i])):
                bb = lp[y]; res.setdefault(x, []).append(dict(alvo=y, tipo='predio_novo', onde=y, ix=round(ix, 2), iz=round(iz, 2), alvo_xz=[round(float(bb[0][0]), 2), round(float(bb[1][0]), 2), round(float(bb[0][2]), 2), round(float(bb[1][2]), 2)]))
json.dump({k: dict(caixa_xz=[round(float(lp[k][0][0]), 2), round(float(lp[k][1][0]), 2), round(float(lp[k][0][2]), 2), round(float(lp[k][1][2]), 2)], cruza=v) for k, v in res.items()}, open('divisas.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
for k, v in sorted(res.items()):
    print(k, [(x['tipo'], x['alvo'].split('/')[-1], x['ix'], x['iz']) for x in v])
