# t09 (26/11/2026): prova POR CONTA, fora do Unity, de que nenhum NPC atravessa as 7 casas novas.
#  - NavMesh: Resources/NavMeshBairros/Vila.asset lido do disco. Cada tile do NavMeshData é um bloco Detour ("DNAV", versão 16 da Unity)
#    precedido do tamanho (int32). Cabeçalho: magic, versão, x, y, layer, polyCount, vertCount, detailMeshCount, detailVertCount,
#    detailTriCount, bvNodeCount (11 int32) + bmin[3], bmax[3], bvQuant (7 float) = 72 bytes; depois vértices (float x,y,z) e
#    polígonos de 32 bytes (verts[6] u16, neis[6] u16, flags u32, vertCount u8, area u8, 2 bytes). Detalhe (altura fina) usado:
#    detailMesh (vertBase u32, triBase u32, vertCount u16, triCount u16), detailVerts (float x,y,z), detailTris (4 u16 na versão 16 da Unity: 3 índices + flags).
#  - Colisores: MeshCollider/BoxCollider de ReeloCityBairros/Bairro_Vila/Vila_Casas_T09/Casa_T09_* na ReeloCity.unity gravada,
#    com a matriz de mundo de cada objeto (malha MeshCollider.m_Mesh lida do .asset).
#  - Critério (o do coordenador): ponto do NavMesh numa grade de 0,5 m na área de cada casa + 0,5 m; o corpo do NPC é uma cápsula de
#    raio 0,25 m de 0,3 a 1,6 m acima do ponto; conta o ponto se a cápsula encosta em algum triângulo/caixa de colisor de casa.
# Uso: python -I prova_navmesh.py <scratchpad>
import sys, os, re, struct, csv, pickle, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ler_cena, malhas
from arvore import Arvore

AQUI = os.path.dirname(os.path.abspath(__file__))
SCR = sys.argv[1]
U = r'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/'
NAV = os.environ.get('T09_NAV') or U + 'Resources/NavMeshBairros/Vila.asset'   # T09_NAV=<outro .asset> = contraprova com o NavMesh antigo
CENA = U + 'Cenas/ReeloCity.unity'
R, Y0, Y1, FOLGA, PASSO = 0.25, 0.3, 1.6, 0.5, 0.5

casas = [r for r in csv.DictReader(open(os.path.join(AQUI, 'casas_t09.csv'), encoding='utf-8'), delimiter=';')]
X0 = min(float(c['x_min']) for c in casas) - 2; X1 = max(float(c['x_max']) for c in casas) + 2
Z0 = min(float(c['z_min']) for c in casas) - 2; Z1 = max(float(c['z_max']) for c in casas) + 2

# ---------------- NavMesh (polígonos com altura do detalhe)
d = open(NAV, 'rb').read()
tris = []   # triângulos do detalhe (3x3) no recorte
ntiles = 0; npolys = 0
for m in re.finditer(b'VAND', d):
    i = m.start()
    L = struct.unpack_from('<i', d, i - 4)[0]
    h = struct.unpack_from('<11i', d, i)
    if h[1] != 16: continue
    _, _, tx, ty, layer, pc, vc, dmc, dvc, dtc, bvc = h
    bmin = struct.unpack_from('<3f', d, i + 44); bmax = struct.unpack_from('<3f', d, i + 56)
    ntiles += 1
    if bmax[0] < X0 or bmin[0] > X1 or bmax[2] < Z0 or bmin[2] > Z1: continue
    o = i + 72
    V = np.array(struct.unpack_from('<%df' % (3 * vc), d, o)).reshape(vc, 3); o += 12 * vc
    polys = []
    for p in range(pc):
        vs = struct.unpack_from('<6H', d, o); nv = d[o + 28]; area = d[o + 29]
        polys.append((vs[:nv], area)); o += 32
    DM = []
    for k in range(dmc):
        DM.append(struct.unpack_from('<IIHH', d, o)); o += 12
    DV = np.array(struct.unpack_from('<%df' % (3 * dvc), d, o)).reshape(dvc, 3) if dvc else np.zeros((0, 3)); o += 12 * dvc
    DT = np.frombuffer(d[o:o + 8 * dtc], dtype="<u2").reshape(dtc, 4); o += 8 * dtc
    if o > i + L: raise SystemExit('formato inesperado no tile %d,%d' % (tx, ty))
    for p, (vs, area) in enumerate(polys):
        npolys += 1
        if p >= len(DM): continue
        vb, tb, dvn, dtn = DM[p]
        for t in range(dtn):
            idx = DT[tb + t][:3]; P = []
            for q in idx:
                P.append(V[vs[q]] if q < len(vs) else DV[vb + q - len(vs)])
            tris.append((np.array(P), area))
print('NavMesh %s: %d tiles, %d triângulos de detalhe no recorte das casas' % (os.path.basename(NAV), ntiles, len(tris)))

def altura_nav(x, z):
    """Alturas do NavMesh na vertical (x, z)."""
    ys = []
    for P, area in tris:
        a, b, c = P[0], P[1], P[2]
        dd = (b[2] - c[2]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[2] - c[2])
        if abs(dd) < 1e-12: continue
        l1 = ((b[2] - c[2]) * (x - c[0]) + (c[0] - b[0]) * (z - c[2])) / dd
        l2 = ((c[2] - a[2]) * (x - c[0]) + (a[0] - c[0]) * (z - c[2])) / dd
        if l1 >= -1e-6 and l2 >= -1e-6 and 1 - l1 - l2 >= -1e-6:
            ys.append((l1 * a[1] + l2 * b[1] + (1 - l1 - l2) * c[1], area))
    return ys

# ---------------- colisores das casas novas
docs = ler_cena.ler(CENA)
pk = SCR + '/fonte_t09prova.pkl'
sys.argv_bak = sys.argv
sys.argv = ['ler_cena', CENA, pk]; ler_cena.main(); sys.argv = sys.argv_bak
a = Arvore(pk)
G = pickle.load(open(SCR + '/guids.pkl', 'rb'))
grp = a.por_caminho('ReeloCityBairros/Bairro_Vila/Vila_Casas_T09')
if grp is None: raise SystemExit('Vila_Casas_T09 não existe na cena')
re_ref = re.compile(r'\{fileID: (-?\d+)(?:, guid: ([0-9a-f]+), type: \d+)?\}')
re_vec = re.compile(r'\{x: ([-\deE.+]+), y: ([-\deE.+]+), z: ([-\deE.+]+)\}')
col_tris = {}   # casa -> lista de triângulos (n,3,3)
ncol = {}
for casa_t in a.filhos[grp]:
    nome = a.nome(casa_t); col_tris[nome] = []; ncol[nome] = 0
    for t in a.descendentes(casa_t):
        go = a.trs[t]['go']
        if not a.ativo(t): continue
        M = a.mundo(t)
        for cid in a.gos[go]['comps']:
            doc = docs.get(cid)
            if doc is None or doc['t'] not in (64, 65): continue
            L = doc['L']
            if any(l.strip() == 'm_Enabled: 0' for l in L) or any(l.strip() == 'm_IsTrigger: 1' for l in L): continue
            ncol[nome] += 1
            if doc['t'] == 64:
                mr = re_ref.search(ler_cena.campo(L, 'm_Mesh'))
                fid, guid = int(mr.group(1)), mr.group(2)
                arq = G.get(guid)
                m = malhas.ler(arq, {fid}).get(fid) if arq and arq.endswith('.asset') else None
                if m is None or not m['subs']: print('  AVISO: malha de colisor não lida', nome, a.nome(t)); continue
                w = (M[:3, :3] @ m['v'].T).T + M[:3, 3]
                col_tris[nome].append(w[np.vstack(m['subs'])])
            else:
                sz = np.array([float(v) for v in re_vec.search(ler_cena.campo(L, 'm_Size')).groups()])
                ce = np.array([float(v) for v in re_vec.search(ler_cena.campo(L, 'm_Center')).groups()])
                cs = np.array([[sx, sy, sz_] for sx in (-.5, .5) for sy in (-.5, .5) for sz_ in (-.5, .5)]) * sz + ce
                w = (M[:3, :3] @ cs.T).T + M[:3, 3]
                F = [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)]
                tt = []
                for q in F: tt += [w[[q[0], q[1], q[2]]], w[[q[0], q[2], q[3]]]]
                col_tris[nome].append(np.array(tt))
    col_tris[nome] = np.vstack(col_tris[nome]) if col_tris[nome] else np.zeros((0, 3, 3))

def dist_seg_tri(p0, p1, T):
    """Distância mínima (aprox., amostrando o segmento a cada 5 cm) do segmento vertical p0-p1 aos triângulos T (n,3,3)."""
    n = max(2, int(np.linalg.norm(p1 - p0) / 0.05) + 1)
    S = p0[None, :] + (p1 - p0)[None, :] * np.linspace(0, 1, n)[:, None]
    a, b, c = T[:, 0], T[:, 1], T[:, 2]
    best = np.full(len(T), np.inf)
    ab, ac = b - a, c - a
    for s in S:
        ap = s - a
        d1 = np.einsum('ij,ij->i', ab, ap); d2 = np.einsum('ij,ij->i', ac, ap)
        bp = s - b; d3 = np.einsum('ij,ij->i', ab, bp); d4 = np.einsum('ij,ij->i', ac, bp)
        cp = s - c; d5 = np.einsum('ij,ij->i', ab, cp); d6 = np.einsum('ij,ij->i', ac, cp)
        va = d3 * d6 - d5 * d4; vb = d5 * d2 - d1 * d6; vc = d1 * d4 - d3 * d2
        den = np.where(np.abs(va + vb + vc) < 1e-12, 1e-12, va + vb + vc)
        v = vb / den; w = vc / den
        q = a + ab * v[:, None] + ac * w[:, None]
        # regiões de vértice/aresta (Ericson, Real-Time Collision Detection 5.1.5)
        m = (d1 <= 0) & (d2 <= 0); q[m] = a[m]
        m = (d3 >= 0) & (d4 <= d3); q[m] = b[m]
        m = (d6 >= 0) & (d5 <= d6); q[m] = c[m]
        m = (vc <= 0) & (d1 >= 0) & (d3 <= 0); t_ = d1 / np.where(d1 - d3 == 0, 1e-12, d1 - d3); q[m] = (a + ab * t_[:, None])[m]
        m = (vb <= 0) & (d2 >= 0) & (d6 <= 0); t_ = d2 / np.where(d2 - d6 == 0, 1e-12, d2 - d6); q[m] = (a + ac * t_[:, None])[m]
        m = (va <= 0) & ((d4 - d3) >= 0) & ((d5 - d6) >= 0); t_ = (d4 - d3) / np.where((d4 - d3) + (d5 - d6) == 0, 1e-12, (d4 - d3) + (d5 - d6)); q[m] = (b + (c - b) * t_[:, None])[m]
        best = np.minimum(best, np.linalg.norm(q - s, axis=1))
    return best.min() if len(best) else np.inf

total = 0; achados = []; rel = []
por_nome = {f"Casa_T09_{c['id']}_G{c['casa_modelo']}": c for c in casas}
for nome, c in sorted(por_nome.items(), key=lambda kv: int(kv[1]['id'])):
    if nome not in col_tris: rel.append(f'{nome}: NÃO ESTÁ NA CENA'); continue
    T = col_tris[nome]
    x0, x1, z0, z1 = float(c['x_min']) - FOLGA, float(c['x_max']) + FOLGA, float(c['z_min']) - FOLGA, float(c['z_max']) + FOLGA
    ychao = float(c['y']) + 0.05
    npts = nnav = ndentro = 0
    for x in np.arange(x0, x1 + 1e-6, PASSO):
        for z in np.arange(z0, z1 + 1e-6, PASSO):
            npts += 1
            for y, area in altura_nav(x, z):
                if abs(y - ychao) > 1.0: continue   # só o NavMesh do chão (telhado/laje ficam fora desta conta)
                nnav += 1
                # tri. de colisor perto do ponto (corte rápido)
                sel = (T[:, :, 0].max(1) >= x - 0.4) & (T[:, :, 0].min(1) <= x + 0.4) & (T[:, :, 2].max(1) >= z - 0.4) & (T[:, :, 2].min(1) <= z + 0.4)
                if not sel.any(): continue
                dmin = dist_seg_tri(np.array([x, y + Y0 + R, z]), np.array([x, y + Y1 - R, z]), T[sel])
                if dmin < R:
                    ndentro += 1; achados.append((nome, round(x, 2), round(y, 2), round(z, 2), round(dmin, 3), area))
    total += ndentro
    rel.append(f'{nome}: {ncol[nome]} colisores, {len(T)} triângulos; grade {npts} pontos, {nnav} no NavMesh do chão; cápsula encosta em colisor: {ndentro}')
for l in rel: print(l)
for a_ in achados[:60]: print('  ENCOSTA', a_)
print('TOTAL de pontos do NavMesh em que a cápsula do NPC entra num colisor das casas novas:', total)
