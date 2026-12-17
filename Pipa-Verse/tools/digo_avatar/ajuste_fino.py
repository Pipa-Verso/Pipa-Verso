# Passo C (20/10/2026): ajuste fino da pele do Genies (D_corpo + D_rosto) à superfície do Digo.
# ICP não rígido: cada ponto vai ao ponto mais próximo da malha do Digo (pele = na superfície; roupa/cabelo/tênis = um
# pouco para dentro), o deslocamento é alisado pela malha (de grosso para fino) e somado aos poucos.
# Presos: anel das pálpebras -> contorno do olho do Digo; linha dos lábios -> linha da boca do Digo; nariz.
# Fora do termo de dados: dedos (a mão do Digo tem os dedos colados) e a boca por dentro.
import bpy, numpy as np, json, time
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
t0 = time.time()
OFF = {0: 0.0, 1: 0.010, 2: 0.012, 3: 0.016, 4: 0.003, 5: 0.010, 6: 0.0, 7: 0.003}


def arr(me, attr='co', n=3, dom=None):
    dom = dom or me.vertices
    a = np.empty(len(dom) * n, np.float32); dom.foreach_get(attr, a); return a.reshape(-1, n).astype(np.float64)


# ---------- alvo: malha do Digo (pose de repouso)
dm = bpy.data.objects['Digo_novo_malha'].data
dco = arr(dm); dlab = np.load(D + "rotulos.npy")
pv = np.empty(len(dm.polygons) * 3, np.int64)
ls = np.empty(len(dm.polygons), np.int64); dm.polygons.foreach_get('loop_total', ls)
assert (ls == 3).all()
vi = np.empty(len(dm.loops), np.int64); dm.loops.foreach_get('vertex_index', vi); tri = vi.reshape(-1, 3)
flab = np.array([np.bincount(r, minlength=8).argmax() for r in dlab[tri]]) if False else None
lt = dlab[tri]
flab = np.where((lt[:, 0] == lt[:, 1]) | (lt[:, 0] == lt[:, 2]), lt[:, 0], lt[:, 1])
bvh = BVHTree.FromPolygons([Vector(v) for v in dco], tri.tolist())
print('bvh', round(time.time() - t0, 1))
# contorno do olho do Digo (vértices do olho vizinhos de não-olho)
ed = arr(dm, 'vertices', 2, dm.edges).astype(np.int64)
borda6 = np.unique(np.concatenate([ed[(dlab[ed[:, 0]] == 6) & (dlab[ed[:, 1]] != 6), 0], ed[(dlab[ed[:, 1]] == 6) & (dlab[ed[:, 0]] != 6), 1]]))
olho_borda = {s: dco[borda6[np.sign(dco[borda6, 0]) == s]] for s in (1, -1)}
# linha da boca do Digo (polilinha medida: x, z, y)
bx = np.linspace(-0.029, 0.029, 59)
bz = np.interp(np.abs(bx), [0, 0.01, 0.02, 0.03], [1.3456, 1.3475, 1.3489, 1.3483])
boca_linha = []
for x_, z_ in zip(bx, bz):
    r = bvh.ray_cast(Vector((x_, -0.4, z_)), Vector((0, 1, 0)))
    if r[0] is not None: boca_linha.append(np.array(r[0]))
boca_linha = np.array(boca_linha)
print('linha da boca', len(boca_linha), boca_linha[[0, len(boca_linha) // 2, -1]].round(4).tolist())
# alvo reverso: amostra da superfície do Digo, já com o recuo de cada região
rng = np.random.default_rng(1)
amostra = rng.choice(len(dco), 90000, replace=False)
dno = arr(dm, 'normal')
alvo_rev = dco[amostra] - dno[amostra] * np.array([OFF[l] for l in dlab[amostra]])[:, None]
rev_ok = ~np.isin(dlab[amostra], [6])

# ---------- fonte: pele do Genies já no tamanho do Digo
objs = [bpy.data.objects['D_corpo'], bpy.data.objects['D_rosto']]
gorig = [arr(bpy.data.objects['G_corpo'].data), arr(bpy.data.objects['G_rosto'].data)]
X0 = np.vstack([arr(o.data) for o in objs]); GO = np.vstack(gorig)
nv = [len(o.data.vertices) for o in objs]; off = [0, nv[0]]
# nós únicos pela posição ORIGINAL do Genies (costuras de UV e emenda rosto/corpo viram um nó só)
chave = np.round(GO / 2e-5).astype(np.int64)
_, no, inv = np.unique(chave, axis=0, return_index=True, return_inverse=True)
inv = inv.ravel(); N = len(no)
X = np.zeros((N, 3)); np.add.at(X, inv, X0); cnt = np.bincount(inv, minlength=N); X /= cnt[:, None]
Xini = X.copy()
GOn = np.zeros((N, 3)); np.add.at(GOn, inv, GO); GOn /= cnt[:, None]
tris = []
for k, o in enumerate(objs):
    me = o.data; v = np.empty(len(me.loops), np.int64); me.loops.foreach_get('vertex_index', v)
    tris.append(inv[v.reshape(-1, 3) + off[k]])
T = np.vstack(tris)
E = np.unique(np.sort(np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), 1), axis=0)
grau = np.bincount(E.ravel(), minlength=N).astype(np.float64)
print('nós', N, 'arestas', len(E))

# máscaras
nomes = [g.name for g in objs[0].vertex_groups]
Wc = np.zeros((nv[0], len(nomes)))
for v in objs[0].data.vertices:
    for g in v.groups: Wc[v.index, g.group] = g.weight
dedo = np.zeros(N, bool)
dd = np.array([any(f in n for f in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')) for n in nomes])
dedo_v = Wc[:, dd].sum(1) > 0.5
dedo[inv[:nv[0]][dedo_v]] = True
lacos = json.load(open(D + "g_rosto_lacos.json"))
gr0 = gorig[1]
aneis = {s: inv[off[1] + np.array([l for l in lacos if len(l) == 18 and np.sign(gr0[l, 0].mean()) == s][0])] for s in (1, -1)}
labios = np.unique(inv[off[1] + np.array(sum([l for l in lacos if len(l) == 28], []))])
# boca por dentro: a partir do laço do fundo da boca (24), sem atravessar os lábios
fundo = inv[off[1] + np.array([l for l in lacos if len(l) == 24][0])]
viz = [[] for _ in range(N)]
for a, b in E: viz[a].append(b); viz[b].append(a)
dentro = np.zeros(N, bool); pilha = list(fundo); lab_set = set(labios.tolist())
while pilha:
    v = pilha.pop()
    if dentro[v]: continue
    dentro[v] = True
    for u in viz[v]:
        if not dentro[u] and u not in lab_set: pilha.append(u)
print('dedos', dedo.sum(), 'boca por dentro', dentro.sum(), 'lábios', len(labios))
# dedos: cada dedo do Genies só procura o MESMO dedo do Digo (a mão do Digo tem os dedos colados)
dmo = bpy.data.objects['Digo_novo_malha']; dn = [g.name for g in dmo.vertex_groups]
ddom = np.full(len(dco), -1); dw = np.zeros(len(dco))
for v in dmo.data.vertices:
    for g in v.groups:
        if g.weight > dw[v.index]: dw[v.index] = g.weight; ddom[v.index] = g.group
ddn = np.array([dn[i] if i >= 0 else '' for i in ddom])
DED = [L + 'Hand' + d for L in ('Left', 'Right') for d in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')]
bvh_dedo = {}
for nomeded in DED:
    mv = np.char.startswith(ddn.astype(str), nomeded)
    mt = mv[tri].all(1)
    if mt.sum() < 10: continue
    bvh_dedo[nomeded] = BVHTree.FromPolygons([Vector(v) for v in dco], tri[mt].tolist())
gdn = np.array(nomes)[Wc.argmax(1)]
dedo_de = np.full(N, '', dtype=object)
for i_v in np.where(dedo_v)[0]:
    nm = gdn[i_v].replace('Bind', '')
    for nomeded in DED:
        if nm.startswith(nomeded): dedo_de[inv[i_v]] = nomeded
print('dedos com alvo', len(bvh_dedo))
# anel do olho: forma do Genies esticada até a largura/altura do olho do Digo, projetada na superfície (de frente)
anel_alvo = {}
for s_ in (1, -1):
    a = aneis[s_]; g2 = GOn[a][:, [0, 2]]; gc = (g2.max(0) + g2.min(0)) / 2; gs = g2.max(0) - g2.min(0)
    e = dco[(dlab == 6) & (np.sign(dco[:, 0]) == s_)][:, [0, 2]]; ec = (e.max(0) + e.min(0)) / 2; es = e.max(0) - e.min(0)
    alvo2 = ec + (g2 - gc) * (es / gs)
    pts_ = []
    for (x_, z_) in alvo2:
        r = bvh.ray_cast(Vector((x_, -0.5, z_)), Vector((0, 1, 0)))
        pts_.append(np.array(r[0]) if r[0] is not None else np.array([x_, -0.14, z_]))
    anel_alvo[s_] = np.array(pts_)
    print('anel', s_, 'escala', (es / gs).round(3))
livre = dentro
fixo_alvo = {}


def normais(X):
    fn = np.cross(X[T[:, 1]] - X[T[:, 0]], X[T[:, 2]] - X[T[:, 0]])
    n = np.zeros_like(X)
    for j in range(3): np.add.at(n, T[:, j], fn)
    return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]


def alisar(Dv, k, peso=None):
    for _ in range(k):
        s = np.zeros_like(Dv); np.add.at(s, E[:, 0], Dv[E[:, 1]]); np.add.at(s, E[:, 1], Dv[E[:, 0]])
        Dv = 0.5 * Dv + 0.5 * s / np.maximum(grau, 1)[:, None]
    return Dv


def mais_perto(P, Q):
    d = ((P[:, None, :] - Q[None]) ** 2).sum(2); return Q[d.argmin(1)]


ITER = 45
for it in range(ITER):
    f = it / (ITER - 1)
    k_alisa = int(round(40 * (1 - f) + 3 * f))
    dmax = 0.08 * (1 - f) + 0.025 * f
    n_s = normais(X)
    Dd = np.zeros_like(X); Wd = np.zeros(N)
    for i in range(N):
        if livre[i]: continue
        if dedo[i]:
            b = bvh_dedo.get(dedo_de[i])
            if b is None: continue
            loc, nor, fi, dist = b.find_nearest(Vector(X[i]))
            if loc is None or dist > dmax: continue
            nor = np.array(nor)
            if np.dot(nor, n_s[i]) < 0.0: continue
            Dd[i] = np.array(loc) - X[i]; Wd[i] = 1.0
            continue
        loc, nor, fi, dist = bvh.find_nearest(Vector(X[i]))
        if loc is None or dist > dmax: continue
        l = flab[fi]
        if l == 6: continue
        nor = np.array(nor)
        if np.dot(nor, n_s[i]) < 0.3: continue
        c = np.array(loc) - nor * OFF[l]
        Dd[i] = c - X[i]; Wd[i] = 1.0
    # reverso: cada ponto da superfície do Digo puxa o nó mais próximo
    kd = KDTree(N)
    for i in range(N): kd.insert(X[i], i)
    kd.balance()
    acc = np.zeros_like(X); ca = np.zeros(N)
    for p in alvo_rev[rev_ok][::2]:
        co_, j, dist = kd.find(p)
        if dist < dmax and not livre[j] and not dedo[j]: acc[j] += p - X[j]; ca[j] += 1
    m = ca > 0
    Dd[m] = (Dd[m] * Wd[m, None] + 0.5 * acc[m] / ca[m, None]) / (Wd[m] + 0.5)[:, None]; Wd[m] += 0.5
    # presos
    for s in (1, -1):
        a = aneis[s]; Dd[a] = anel_alvo[s] - X[a]; Wd[a] = 6.0
    Dd[labios] = mais_perto(X[labios], boca_linha) - X[labios]; Wd[labios] = 6.0
    # alisar deslocamento ponderado (nós sem dado recebem dos vizinhos)
    num = alisar(Dd * Wd[:, None], k_alisa); den = alisar(Wd[:, None], k_alisa)
    Ds = num / np.maximum(den, 1e-6)
    passo = 0.5 if it < ITER - 5 else 0.8
    X = X + passo * Ds
    if it % 5 == 0 or it == ITER - 1:
        err = np.linalg.norm(Dd[Wd > 0], axis=1)
        print(f'it {it:2d} alisa {k_alisa:2d} dmax {dmax:.3f} erro médio {err.mean()*1000:.1f} mm p95 {np.percentile(err,95)*1000:.1f} mm  {time.time()-t0:.0f}s')

np.savez(D + "ajuste_fino.npz", X=X, Xini=Xini, GOn=GOn, inv=inv, nv=np.array(nv), aneisE=aneis[1], aneisD=aneis[-1], labios=labios, dentro=np.where(dentro)[0])
# grava: base e expressões recebem o mesmo deslocamento
for k, o in enumerate(objs):
    me = o.data; idx = inv[off[k]:off[k] + nv[k]]
    base = arr(me)
    desl = X[idx] - X0[off[k]:off[k] + nv[k]]
    if me.shape_keys:
        for kb in me.shape_keys.key_blocks:
            a = np.empty(nv[k] * 3, np.float32); kb.data.foreach_get('co', a)
            kb.data.foreach_set('co', (a.reshape(-1, 3) + desl).astype(np.float32).ravel())
    me.vertices.foreach_set('co', (base + desl).astype(np.float32).ravel())
    me.update()
print('fim', round(time.time() - t0, 1), 's')
