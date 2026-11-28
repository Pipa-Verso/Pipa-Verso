# Verificação da toalha (06/10/2026): em cada 4 quadros de 80 a 319, quantos vértices do pano estão DENTRO da malha do corpo
# (Default deformado) ou da cadeira, e o mais fundo (normal da face mais próxima + paridade de raios em 6 direções).
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; ob = bpy.data.objects["Toalha"]; CORPO = bpy.data.objects["Default"]
raiz = [o for o in bpy.data.collections["Barbearia"].objects if o.type == "EMPTY" and o.name.startswith("cadeira_barbeiro")][0]
CAD = [o for o in raiz.children_recursive if o.type == 'MESH']
cv, cf = [], []
for o in CAD:
    b = len(cv); cv += [o.matrix_world @ v.co for v in o.data.vertices]; cf += [tuple(b + i for i in p.vertices) for p in o.data.polygons]
ARV_C = BVHTree.FromPolygons(cv, cf)
D = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
def dentro(arv, w):
    loc, nrm, _, d = arv.find_nearest(w)
    if loc is None or (w - loc).dot(nrm) >= 0 or d > 0.15: return 0.0
    n = sum(1 for dd in D if (lambda h: h[0] is not None and h[1].dot(dd) > 0)(arv.ray_cast(w + dd * 0.0005, dd, 1.5)))
    return d if n >= 5 else 0.0
pior = {"corpo": (0, None), "cadeira": (0, None)}; tot = {"corpo": 0, "cadeira": 0}
for fr in range(80, 320, 4):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    mc = CORPO.evaluated_get(dg).to_mesh(); arv_b = BVHTree.FromPolygons([CORPO.matrix_world @ v.co for v in mc.vertices], [tuple(p.vertices) for p in mc.polygons]); CORPO.evaluated_get(dg).to_mesh_clear()
    mt = ob.evaluated_get(dg).to_mesh(); ws = [ob.matrix_world @ v.co for v in mt.vertices]; ob.evaluated_get(dg).to_mesh_clear()
    for nome, arv in (("corpo", arv_b), ("cadeira", ARV_C)):
        n = 0
        for w in ws:
            d = dentro(arv, w)
            if d > 0.002:
                n += 1
                if d > pior[nome][0]: pior[nome] = (d, fr)
        tot[nome] += n
for k in pior: print(k, "| vértices dentro (>2 mm, somados em 60 quadros):", tot[k], "| mais fundo:", round(pior[k][0] * 1000, 1), "mm no quadro", pior[k][1])
sc.frame_set(80)
