# Passo E2 (21/10/2026): pesos de pele do Digo antigo (aprovados nas 14 animações) nas roupas e no corpo novo.
# As roupas saíram da superfície do Digo antigo -> peso = baricêntrico do triângulo mais próximo dele.
# Corpo: idem, menos mãos/dedos (o Digo antigo tem os dedos colados; lá ficam os pesos do Genies), com mistura no pulso.
import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
rig = bpy.data.objects['Digo_novo_rig']; rig.data.pose_position = 'REST'
src = bpy.data.objects['Digo_novo_malha']; me_s = src.data
co = np.empty(len(me_s.vertices) * 3, np.float32); me_s.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
vi = np.empty(len(me_s.loops), np.int64); me_s.loops.foreach_get('vertex_index', vi); tri = vi.reshape(-1, 3)
bv = BVHTree.FromPolygons([Vector(p) for p in co], tri.tolist())
nomes = [g.name for g in src.vertex_groups]
W = np.zeros((len(co), len(nomes)), np.float32)
for v in me_s.vertices:
    for g in v.groups: W[v.index, g.group] = g.weight
W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
DED = ('Hand', 'Thumb', 'Index', 'Middle', 'Ring', 'Pinky')


def pesos_de(P):
    out = np.zeros((len(P), len(nomes)), np.float32)
    for i, p in enumerate(P):
        loc, nor, fi, d = bv.find_nearest(Vector(p))
        a, b, c = co[tri[fi]]; loc = np.array(loc)
        v0, v1, v2 = b - a, c - a, loc - a
        d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
        den = d00 * d11 - d01 * d01 or 1e-12
        w1 = (d11 * d20 - d01 * d21) / den; w2 = (d00 * d21 - d01 * d20) / den
        bw = np.clip([1 - w1 - w2, w1, w2], 0, 1); bw /= bw.sum()
        out[i] = bw @ W[tri[fi]]
    return out


def gravar(ob, Wn, manter=None):
    velhos = {g.name: g for g in ob.vertex_groups if not g.name.startswith(('esconde', 'previa'))}
    Wv = None
    if manter is not None:
        Wv = np.zeros((len(ob.data.vertices), len(nomes)), np.float32)
        idx = {g.index: g.name for g in velhos.values()}
        for v in ob.data.vertices:
            for g in v.groups:
                n = idx.get(g.group)
                if n in nomes: Wv[v.index, nomes.index(n)] = g.weight
        Wv /= np.maximum(Wv.sum(1, keepdims=True), 1e-9)
        Wn = Wn * (1 - manter[:, None]) + Wv * manter[:, None]
    for g in list(velhos.values()): ob.vertex_groups.remove(g)
    for j, n in enumerate(nomes):
        m = Wn[:, j] > 0.002
        if not m.any(): continue
        g = ob.vertex_groups.new(name=n)
        for i in np.nonzero(m)[0]: g.add([int(i)], float(Wn[i, j]), 'REPLACE')


for nome in ['P_camiseta', 'P_bermuda', 'P_meiaE', 'P_meiaD', 'P_tenisE', 'P_tenisD']:
    ob = bpy.data.objects[nome]
    P = np.array([v.co for v in ob.data.vertices])
    gravar(ob, pesos_de(P)); print(nome, 'pesos do Digo antigo')
# corpo
ob = bpy.data.objects['D_corpo']
P = np.array([v.co for v in ob.data.vertices])
gi = {g.index: g.name for g in ob.vertex_groups}
mao = np.zeros(len(P), np.float32)
for v in ob.data.vertices:
    for g in v.groups:
        if any(k in gi[g.group] for k in DED): mao[v.index] += g.weight
# mistura no pulso: mão inteira = Genies; antebraço perto do pulso = transição
mao = np.clip(mao * 1.5, 0, 1)
gravar(ob, pesos_de(P), manter=mao)
print('D_corpo: pesos do Digo antigo (mãos com os do Genies):', int((mao > 0.5).sum()), 'vértices de mão')
print('ok')
