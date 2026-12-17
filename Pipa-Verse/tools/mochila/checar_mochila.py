# Confere a mochila vestida: (1) vértices das alças e da mochila dentro do corpo, confirmado por raios (5 de 6 por
# dentro); (2) folga entre a face da mochila virada para o corpo e as costas, por faixa de altura.
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
MOCHILA = globals().get("MOCHILA", "mochila_montblank")
M = bpy.data.objects["Default"]; F = bpy.data.objects["unified-face"]
dg = bpy.context.evaluated_depsgraph_get()
def malha(o):
    me = o.evaluated_get(dg).to_mesh(); vs = [o.matrix_world @ v.co for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]; o.evaluated_get(dg).to_mesh_clear(); return vs, fs
vb, fb = malha(M); vr, fr = malha(F)
arv = BVHTree.FromPolygons(vb + vr, fb + [tuple(len(vb) + i for i in f) for f in fr])
DIRS = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
def dentro(w):
    loc, nrm, i, d = arv.find_nearest(w)
    if loc is None or (w - loc).dot(nrm) >= 0: return 0.0
    n = sum(1 for dd in DIRS if (lambda h: h[0] is not None and h[1].dot(dd) > 0)(arv.ray_cast(w + dd * 0.0005, dd, 0.6)))
    return d if n >= 5 else 0.0
raiz = bpy.data.objects["VEST_" + MOCHILA]
for o in raiz.children:
    if o.type != 'MESH' or ("ALCA_ORIGINAL" in o.name): continue
    prof = [dentro(o.matrix_world @ v.co) for v in o.data.vertices]
    n = sum(1 for p in prof if p > 0)
    print(o.name, "vértices dentro do corpo:", n, "prof máx mm", round(max(prof) * 1000, 1))
bag = [o.matrix_world @ v.co for o in raiz.children if o.type == 'MESH' and not o.name.startswith("ALCA_") and not ("ALCA_ORIGINAL" in o.name) for v in o.data.vertices]
z0, z1 = min(p.z for p in bag), max(p.z for p in bag)
for k in range(6):
    za, zb = z0 + (z1 - z0) * k / 6, z0 + (z1 - z0) * (k + 1) / 6
    fat = [p for p in bag if za <= p.z < zb]
    if not fat: continue
    ymin = min(p.y for p in fat)
    face = [p for p in fat if p.y < ymin + 0.01]
    gaps = [arv.find_nearest(p)[3] for p in face]
    print(f"altura {za:.2f}-{zb:.2f}: folga até as costas mín {min(gaps)*1000:.0f} mm, média {sum(gaps)/len(gaps)*1000:.0f} mm")
