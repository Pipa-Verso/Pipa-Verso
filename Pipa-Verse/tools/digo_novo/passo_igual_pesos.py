# IGUAL ao Digo antigo (ordem do Eduardo, 09/10): esqueleto = cópia exata do Digo_rig; pesos = os do Digo antigo (char1.001)
# copiados para o corpo novo pelo ponto mais próximo da superfície antiga (mesmo personagem, mesmo tamanho, mesma pose T).
import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D = bpy.data.objects["Digo_rig"]; V = bpy.data.objects["char1.001"]; N = bpy.data.objects["Digo_novo_malha"]
col = bpy.data.collections["Digo_novo"]
velho = bpy.data.objects.get("Digo_novo_rig")
if velho: bpy.data.objects.remove(velho, do_unlink=True)
R = D.copy(); R.data = D.data.copy(); R.name = "Digo_novo_rig"; R.data.name = "Digo_novo_rig"; R.animation_data_clear()
for c in list(R.users_collection): c.objects.unlink(R)
col.objects.link(R)
R.parent = None; R.matrix_world = D.matrix_world.copy()
for pb in R.pose.bones: pb.matrix_basis.identity()
if col not in N.users_collection: col.objects.link(N)
for c in list(N.users_collection):
    if c != col: c.objects.unlink(N)
# superfície antiga (repouso)
mv = V.data; M = V.matrix_world
vco = np.array([tuple(M @ v.co) for v in mv.vertices])
mv.calc_loop_triangles()
tris = np.array([tuple(t.vertices) for t in mv.loop_triangles])
# um lado só copia do mesmo lado (perto da virilha o mais próximo caía na perna do outro lado e rasgava o short)
cx = vco[tris].mean(1)[:, 0]
SUB = {s_: np.nonzero((cx * s_) > -0.012)[0] for s_ in (1, -1)}
BVH = {s_: BVHTree.FromPolygons([Vector(p) for p in vco], tris[SUB[s_]].tolist()) for s_ in (1, -1)}
nomes = [g.name for g in V.vertex_groups]
Wv = np.zeros((len(vco), len(nomes)))
for v in mv.vertices:
    for g in v.groups: Wv[v.index, g.group] = g.weight
# head_end/headfront somados no Head (como no Digo antigo)
for extra in ("head_end", "headfront"):
    if extra in nomes: Wv[:, nomes.index("Head")] += Wv[:, nomes.index(extra)]
manter = [i for i, n in enumerate(nomes) if n not in ("head_end", "headfront")]
# corpo novo
nv = len(N.data.vertices); co = np.empty(nv * 3); N.data.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
Mn = np.array(N.matrix_world); co = co @ Mn[:3, :3].T + Mn[:3, 3]
ti = np.empty(nv, np.int64); pt = np.empty((nv, 3)); dist = np.empty(nv)
for i in range(nv):
    s_ = 1 if co[i, 0] >= 0 else -1
    loc, nor, idx, d = BVH[s_].find_nearest(Vector(co[i])); ti[i] = SUB[s_][idx]; pt[i] = loc; dist[i] = d
a, b, c = vco[tris[ti, 0]], vco[tris[ti, 1]], vco[tris[ti, 2]]
v0, v1, v2 = b - a, c - a, pt - a
d00 = (v0 * v0).sum(1); d01 = (v0 * v1).sum(1); d11 = (v1 * v1).sum(1); d20 = (v2 * v0).sum(1); d21 = (v2 * v1).sum(1)
den = np.maximum(d00 * d11 - d01 * d01, 1e-12); bv = (d11 * d20 - d01 * d21) / den; bw = (d00 * d21 - d01 * d20) / den; bu = 1 - bv - bw
bar = np.clip(np.stack([bu, bv, bw], 1), 0, 1); bar /= bar.sum(1, keepdims=True)
W = (Wv[tris[ti, 0]] * bar[:, :1] + Wv[tris[ti, 1]] * bar[:, 1:2] + Wv[tris[ti, 2]] * bar[:, 2:3])[:, manter]
# suavização AO LONGO DA SUPERFÍCIE: os 974 pedaços são juntados pelas costuras (mesma posição = mesmo nó) e os pesos são
# alisados pelas arestas desse grafo; não vaza entre braço e tronco nem entre as pernas, e as costuras ficam iguais.
ITER = globals().get("ITER", 25)
chv0 = np.round(co / 1e-5).astype(np.int64); _, no = np.unique(chv0, axis=0, return_inverse=True); no = no.ravel(); nn = no.max() + 1
ed = np.empty(len(N.data.edges) * 2, dtype=np.int64); N.data.edges.foreach_get("vertices", ed); ed = no[ed.reshape(-1, 2)]
ed = ed[ed[:, 0] != ed[:, 1]]; ed = np.unique(np.sort(ed, 1), axis=0)
cnt = np.bincount(no, minlength=nn).astype(float)
Wn = np.zeros((nn, W.shape[1])); np.add.at(Wn, no, W); Wn /= cnt[:, None]
grau = np.bincount(ed.ravel(), minlength=nn).astype(float); grau[grau == 0] = 1
for _ in range(ITER):
    sm = np.zeros_like(Wn); np.add.at(sm, ed[:, 0], Wn[ed[:, 1]]); np.add.at(sm, ed[:, 1], Wn[ed[:, 0]])
    Wn = 0.5 * Wn + 0.5 * sm / grau[:, None]
W = Wn[no]
W[W < 0.005] = 0; W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
print("nós soldados", nn, "arestas", len(ed), "iterações", ITER)
chv = np.round(co / 1e-5).astype(np.int64); _, pinv = np.unique(chv, axis=0, return_inverse=True); pinv = pinv.ravel()
mx = np.zeros((pinv.max() + 1, W.shape[1])); mn = np.ones_like(mx); np.maximum.at(mx, pinv, W); np.minimum.at(mn, pinv, W)
print("maior diferença de peso entre duplicados:", round(float((mx - mn).max()), 6))
print("distância até a superfície antiga: mediana %.3f m, 99%% %.3f m, máx %.3f m" % (np.median(dist), np.percentile(dist, 99), dist.max()))
N.vertex_groups.clear()
for k, i in enumerate(manter):
    g = N.vertex_groups.new(name=nomes[i]); w = W[:, k]; idx = np.nonzero(w)[0]
    for val in np.unique(np.round(w[idx], 3)):
        g.add(idx[np.round(w[idx], 3) == val].tolist(), float(val), 'REPLACE')
for m in list(N.modifiers): N.modifiers.remove(m)
N.parent = R; N.matrix_parent_inverse = R.matrix_world.inverted()
am = N.modifiers.new("Armature", 'ARMATURE'); am.object = R
print("pesos do Digo antigo copiados:", [nomes[i] for i in manter])
