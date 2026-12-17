# Passo H: sobrancelhas 3D (P_sobrancelha) acompanham as expressões do rosto (D_rosto).
# Cada vértice preso ao triângulo de pele mais próximo (baricêntrico + afastamento pela normal); para cada forma do rosto
# a sobrancelha ganha a forma de mesmo nome. Branco do olho: escurece para as bordas (sombra das pálpebras).
import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ro = bpy.data.objects['D_rosto']; sb = bpy.data.objects['P_sobrancelha']
kb = ro.data.shape_keys.key_blocks
def co_de(k):
    a = np.empty(len(ro.data.vertices) * 3, np.float32); k.data.foreach_get('co', a); return a.reshape(-1, 3).astype(np.float64)
B = co_de(kb[0]); T = np.array([tuple(p.vertices) for p in ro.data.polygons])
bv = BVHTree.FromPolygons([Vector(p) for p in B], T.tolist())
S = np.array([v.co for v in sb.data.vertices], np.float64)
lig = []
for p in S:
    loc, nor, fi, d = bv.find_nearest(Vector(p))
    a, b, c = B[T[fi]]
    v0, v1, v2 = b - a, c - a, np.array(loc) - a
    d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
    den = d00 * d11 - d01 * d01
    w1 = (d11 * d20 - d01 * d21) / den; w2 = (d00 * d21 - d01 * d20) / den
    lig.append((fi, np.array([1 - w1 - w2, w1, w2]), p - np.array(loc)))
if sb.data.shape_keys is None: sb.shape_key_add(name='Basis', from_mix=False)
for k in kb[1:]:
    P = co_de(k); novo = np.zeros_like(S)
    for i, (fi, w, off) in enumerate(lig):
        tri = P[T[fi]]; tri0 = B[T[fi]]
        n0 = np.cross(tri0[1] - tri0[0], tri0[2] - tri0[0]); n1 = np.cross(tri[1] - tri[0], tri[2] - tri[0])
        n0 /= np.linalg.norm(n0) + 1e-12; n1 /= np.linalg.norm(n1) + 1e-12
        # afastamento gira junto com o triângulo (componente normal segue a nova normal)
        on = off @ n0; ot = off - on * n0
        novo[i] = w @ tri + ot + on * n1
    sk = sb.data.shape_keys.key_blocks.get(k.name) or sb.shape_key_add(name=k.name, from_mix=False)
    sk.data.foreach_set('co', novo.astype(np.float32).ravel()); sk.value = 0.0
print('sobrancelha: formas', len(sb.data.shape_keys.key_blocks) - 1)
# branco do olho com sombra nas bordas (centro = íris achada em texturas_pos)
import json
cent = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/dados/iris.json"))
for base in ['olhoE', 'olhoD']:
    im = bpy.data.images[base + '_cor']; w, h = im.size
    a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); a = a.reshape(h, w, 4)
    cx, cy, raio = cent[base]
    yy, xx = np.mgrid[0:h, 0:w]
    r = np.hypot(yy - cy, xx - cx) / raio
    f = 1.0 - 0.45 * np.clip((r - 1.4) / 2.2, 0, 1) ** 1.2
    a[..., :3] *= f[..., None]
    im.pixels.foreach_set(a.ravel()); im.update(); im.save()
print('ok')
