# Passo C2: olhos e boca por dentro com o FORMATO do Genies (sem esticar), posicionados por semelhança
# (giro + escala única + translação) calculada da região em volta (pálpebras / lábios) do Genies original para o ajuste fino.
# Cílios: seguem o deslocamento dos nós da pele mais próximos. Confere: nada da boca/olho atravessa a pele.
import bpy, numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree
D = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/"
z = np.load(D + "ajuste_fino.npz"); X, X0, GOn = z['X'].copy(), z['Xini'], z['GOn']
inv, nv = z['inv'], z['nv']; dentro = z['dentro']

def umeyama(P, Q):
    mp, mq = P.mean(0), Q.mean(0); A, B = P - mp, Q - mq
    U, S, Vt = np.linalg.svd(B.T @ A / len(P))
    d = np.sign(np.linalg.det(U @ Vt)); Dm = np.diag([1, 1, d])
    R = U @ Dm @ Vt; s = (S * np.diag(Dm)).sum() / (A ** 2).sum(1).mean()
    return s, R, mq - s * R @ mp

def chaves(ob):
    me = ob.data; out = []
    for kb in me.shape_keys.key_blocks:
        a = np.empty(len(me.vertices) * 3, np.float32); kb.data.foreach_get('co', a); out.append((kb.name, a.reshape(-1, 3).astype(np.float64)))
    return out

def gravar(ob, nome_co):
    me = ob.data
    for kb in me.shape_keys.key_blocks: kb.data.foreach_set('co', nome_co[kb.name].astype(np.float32).ravel())
    me.vertices.foreach_set('co', nome_co[me.shape_keys.key_blocks[0].name].astype(np.float32).ravel()); me.update()

sim = lambda S, V: S[0] * V @ S[1].T + S[2]
# ---- boca: região em volta dos lábios (fora da boca por dentro)
lab = z['labios']; cg = GOn[lab].mean(0)
viz = (np.linalg.norm(GOn - cg, axis=1) < 0.035); viz[dentro] = False
SB = umeyama(GOn[viz], X[viz])
print('boca: escala', round(SB[0], 3), 'nós usados', viz.sum(), 'resíduo mm', round(float(np.linalg.norm(sim(SB, GOn[viz]) - X[viz], axis=1).mean() * 1000), 1))
X[dentro] = sim(SB, GOn[dentro])
# forma = Genies posicionado; movimento = o mesmo do queixo/lábios (deltas do encaixe grosso, que a pele também usa)
for nome in ['dentes', 'gengiva', 'lingua']:
    g = bpy.data.objects['G_' + nome]; d_ = bpy.data.objects['D_' + nome]
    cg_ = chaves(g); cd_ = dict(chaves(d_)); b0 = sim(SB, cg_[0][1]); c0 = cd_[cg_[0][0]]
    gravar(d_, {n: b0 + (cd_[n] - c0) for n, V in cg_})
# ---- olhos
for s_, nome, an in [(1, 'olhoE', z['aneisE']), (-1, 'olhoD', z['aneisD'])]:
    c = GOn[an].mean(0)
    viz = np.linalg.norm(GOn - c, axis=1) < 0.03
    SO = umeyama(GOn[viz], X[viz])
    print(nome, 'escala', round(SO[0], 3), 'resíduo mm', round(float(np.linalg.norm(sim(SO, GOn[viz]) - X[viz], axis=1).mean() * 1000), 1))
    gravar(bpy.data.objects['D_' + nome], {n: sim(SO, V) + np.array([0, 0.002, 0]) for n, V in chaves(bpy.data.objects['G_' + nome])})
# ---- pele: a boca por dentro do rosto passa a ser a do Genies posicionada (base e expressões)
ro = bpy.data.objects['D_rosto']; gro = bpy.data.objects['G_rosto']
idx = inv[nv[0]:]; m = np.isin(idx, dentro)
novo = {}
chro = chaves(ro); G0r = chaves(gro)[0][1]; V0 = chro[0][1]
for n, V in chro:
    V = V.copy(); V[m] = sim(SB, G0r[m]) + (V[m] - V0[m]); novo[n] = V
gravar(ro, novo)
np.save(D + "X_final.npy", X)
# ---- cílios
kd = KDTree(len(X0))
for i, p in enumerate(X0): kd.insert(p, i)
kd.balance()
ob = bpy.data.objects['D_cilios']; ch = chaves(ob); base = ch[0][1]
desl = np.zeros_like(base)
for i, p in enumerate(base):
    vz = kd.find_n(p, 6); w = np.array([1 / max(d, 1e-4) for _, _, d in vz]); w /= w.sum()
    desl[i] = sum(wi * (X[j] - X0[j]) for wi, (_, j, _) in zip(w, vz))
gravar(ob, {n: V + desl for n, V in ch})
# ---- conferência: pontos da boca/olho do lado de fora da pele (neutro e expressão com o mesmo nome)
def pele_bvh(chave):
    pts, tri = [], []
    base_i = 0
    for nome in ['D_corpo', 'D_rosto']:
        o = bpy.data.objects[nome]; me = o.data
        kb = me.shape_keys.key_blocks.get(chave) if me.shape_keys else None
        kb = kb or (me.shape_keys.key_blocks[0] if me.shape_keys else None)
        a = np.empty(len(me.vertices) * 3, np.float32)
        (kb.data if kb else me.vertices).foreach_get('co', a)
        v = np.empty(len(me.loops), np.int64); me.loops.foreach_get('vertex_index', v); t = v.reshape(-1, 3)
        if nome == 'D_rosto': t = t[~np.isin(idx[t], dentro).any(1)]
        pts.append(a.reshape(-1, 3)); tri.append(t + base_i); base_i += len(me.vertices)
    P = np.vstack(pts); return BVHTree.FromPolygons([Vector(p) for p in P], np.vstack(tri).tolist())
for chave in ['Basis', 'JAW_DROP', 'EYES_CLOSED_L', 'LIP_CORNER_PULLER_L']:
    bv = pele_bvh(chave)
    for nome in ['D_dentes', 'D_gengiva', 'D_lingua', 'D_olhoE', 'D_olhoD']:
        me = bpy.data.objects[nome].data; kb = me.shape_keys.key_blocks.get(chave) or me.shape_keys.key_blocks[0]
        a = np.empty(len(me.vertices) * 3, np.float32); kb.data.foreach_get('co', a); a = a.reshape(-1, 3)
        fora = 0; pior = 0
        for p in a:
            loc, nor, fi, dist = bv.find_nearest(Vector(p))
            if loc is None: continue
            f = np.dot(np.array(p) - np.array(loc), np.array(nor))
            if f > 0.0005: fora += 1; pior = max(pior, f)
        if fora: print('  ', chave, nome, 'fora da pele', fora, 'pior mm', round(pior * 1000, 1))
print('conferência feita')

