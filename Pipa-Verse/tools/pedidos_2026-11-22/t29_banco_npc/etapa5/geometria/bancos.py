# Geometria real dos bancos da ReeloCity (cena + malhas .asset), fora do Unity.
import pickle, os, sys, math, re, struct, json
import numpy as np
S = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p03_bancos")
M = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\ReeloCity\Malhas"
ARQ = {'0df6bb5d41c2a034dad27b70097316c7': 'Alameda.asset', '238490b1d4f665a409c615412a2537af': 'Bosque.asset', 'e962d1127dfeb0641bff2ea723bbc7e0': 'Interior_SedeLinhaFrente.asset',
       'e8e658cf24062374bbd932a30a38755c': 'Mobiliario.asset', '7c86342c1ad85e647a5d387caf5c047e': 'Palco.asset'}
d = pickle.load(open(os.path.join(S, 'cena.pkl'), 'rb')); go, tr, mf, mc = d['go'], d['tr'], d['mf'], d['mc']

def ler_malhas(caminho):
    t = open(caminho, encoding='utf-8', errors='replace').read(); out = {}
    for doc in re.split(r'\n--- ', t):
        m = re.match(r'(?:--- )?!u!43 &(-?\d+)', doc)
        if not m: continue
        vc = int(re.search(r'm_VertexCount: (\d+)', doc).group(1))
        data = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]*)', doc).group(1))
        if not vc: continue
        stride = len(data) // vc
        pos = np.array([struct.unpack_from('<3f', data, i * stride) for i in range(vc)])
        ib = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]*)', doc).group(1)); fmt = re.search(r'm_IndexFormat: (\d)', doc).group(1)
        idx = np.frombuffer(ib, dtype='<u2' if fmt == '0' else '<u4').astype(int).reshape(-1, 3)
        out[m.group(1)] = (re.search(r'm_Name: (.*)', doc).group(1).strip(), pos, idx)
    return out
cache = {}
def malha(fid, guid):
    if guid not in cache: cache[guid] = ler_malhas(os.path.join(M, ARQ[guid]))
    c = cache[guid]
    if fid in c: return c[fid]
    if fid == '4300000' and len(c) == 1: return list(c.values())[0]
    return None

def mq(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def mundo(tid):
    Mx = np.eye(4); ok = True
    while tid and tid != '0':
        t = tr.get(tid)
        if t is None or t['p'] is None: ok = False; break
        L = np.eye(4); L[:3, :3] = mq(t['q']) @ np.diag(t['s']); L[:3, 3] = t['p']; Mx = L @ Mx; tid = t['pai']
    return Mx, ok
tr_do_go = {t['go']: k for k, t in tr.items() if t['go']}

def analisar(nome, W):
    # W: vértices no mundo (Unity: y para cima), tris
    pos, idx = W
    xz = pos[:, [0, 2]]; c = xz.mean(0); cov = np.cov((xz - c).T); w, v = np.linalg.eigh(cov); eixo = v[:, 1]; lado = np.array([-eixo[1], eixo[0]])
    yaw = math.degrees(math.atan2(eixo[1], eixo[0])) % 180.0
    desal = min(yaw % 90, 90 - yaw % 90)
    # amostras nos triângulos
    A, B, C = pos[idx[:, 0]], pos[idx[:, 1]], pos[idx[:, 2]]
    pts = [pos]
    rng = np.random.default_rng(1)
    area = 0.5 * np.linalg.norm(np.cross(B - A, C - A), axis=1)
    n = np.minimum(4000, np.maximum(1, (area / 1e-4).astype(int)))
    for a, b, cc, k in zip(A, B, C, n):
        r = rng.random((k, 2)); s = np.sqrt(r[:, 0]); u = 1 - s; vv = s * (1 - r[:, 1]); ww = s * r[:, 1]
        pts.append(u[:, None] * a + vv[:, None] * b + ww[:, None] * cc)
    P = np.vstack(pts)
    al = (P[:, [0, 2]] - c) @ eixo; tv = (P[:, [0, 2]] - c) @ lado; y = P[:, 1]; y0 = pos[:, 1].min()
    comp = al.max() - al.min(); larg = tv.max() - tv.min()
    # perfil transversal: topo por faixa de 1 cm, só no miolo (60 % do comprimento) -> sem braços
    mio = np.abs(al - (al.max() + al.min()) / 2) < comp * 0.3
    t0 = tv.min(); nb = int(math.ceil(larg / 0.01)) + 1; topo = np.full(nb, -1.0)
    bi = ((tv[mio] - t0) / 0.01).astype(int); np.maximum.at(topo, bi, y[mio] - y0)
    seat = (topo > 0.30) & (topo < 0.62); enc = topo > 0.65
    if not seat.any(): return dict(nome=nome, erro='sem assento', comp=comp, larg=larg, alt=pos[:, 1].max() - y0)
    hs = float(np.median(topo[seat]))
    i_s = np.where(seat)[0]; i_e = np.where(enc)[0]
    tem_enc = len(i_e) > 0
    # frente = lado oposto ao encosto
    if tem_enc:
        if i_e.mean() < i_s.mean(): borda = i_s.max(); enc_frente = i_e.max(); prof = (borda - enc_frente) * 0.01; sent = +1
        else: borda = i_s.min(); enc_frente = i_e.min(); prof = (enc_frente - borda) * 0.01; sent = -1
    else: prof = (i_s.max() - i_s.min()) * 0.01; sent = 0
    return dict(nome=nome, comp=round(comp, 3), larg=round(larg, 3), alt=round(float(pos[:, 1].max() - y0), 3), y0=round(float(y0), 3), assento=round(hs, 3), topo_mundo=round(float(y0 + hs), 3),
                encosto=tem_enc, prof_assento=round(float(prof), 3), yaw=round(yaw, 1), desalinhado=round(desal, 1), cx=round(float(c[0]), 2), cz=round(float(c[1]), 2),
                caixa_x=round(float(np.ptp(pos[:, 0])), 2), caixa_z=round(float(np.ptp(pos[:, 2])), 2))
res = []
for k, g in go.items():
    n = g['nome']; nl = n.lower()
    if not nl.startswith('banco') or '_pe' in nl: continue
    if k not in mf or mf[k][1] not in ARQ: res.append(dict(nome=n, erro='sem malha ' + str(mf.get(k)))); continue
    m = malha(*mf[k])
    if m is None: res.append(dict(nome=n, erro='malha não achada ' + str(mf[k]))); continue
    Mx, ok = mundo(tr_do_go.get(k))
    pos = (np.c_[m[1], np.ones(len(m[1]))] @ Mx.T)[:, :3]
    r = analisar(n, (pos, m[2])); r['malha'] = m[0]; r['ativo'] = g['ativo']; r['tr_ok'] = ok; res.append(r)
json.dump(res, open(os.path.join(S, 'bancos.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
for r in sorted(res, key=lambda r: r['nome']):
    if 'erro' in r: print(r['nome'], 'ERRO', r['erro'], r.get('comp'), r.get('larg'), r.get('alt'))
    else: print('%-22s malha %-22s comp %.2f larg %.2f alt %.2f | assento %.3f (y0 %.2f topo mundo %.3f) enc %s prof %.2f | yaw %5.1f desal %4.1f | caixa %.2f x %.2f | c (%.2f, %.2f)' % (
        r['nome'], r['malha'][:22], r['comp'], r['larg'], r['alt'], r['assento'], r['y0'], r['topo_mundo'], 'S' if r['encosto'] else 'N', r['prof_assento'], r['yaw'], r['desalinhado'], r['caixa_x'], r['caixa_z'], r['cx'], r['cz']))
