# Vaso só no chão (Eduardo, 03/10: "quem é que coloca vaso de planta em telhado"): apaga todo vaso cuja base está mais de
# 0,6 m acima do chão (morro/patamar) no ponto dele — telhados, lajes, muretas. Roda via tools/bl.sh.
import bpy, os, collections
from mathutils import Vector
from mathutils.bvhtree import BVHTree
dg = bpy.context.evaluated_depsgraph_get()
arv = {n: BVHTree.FromObject(bpy.data.objects[n], dg) for n in ("Morro_miolo", "Morro_anel", "inst24_1_tri_pedra_fff4e0_1_1_n")}
def chao(x, y):
    m = None
    for t in arv.values():
        h = t.ray_cast(Vector((x, y, 600)), Vector((0, 0, -1)))
        if h[0] is not None and (m is None or h[0].z > m): m = h[0].z
    return m
vs = [o for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith("Vaso_")]
apag = 0; alt = collections.Counter()
for v in vs:
    p = v.matrix_world.translation; z = chao(p.x, p.y)
    if z is None or p.z - z > 0.6:
        alt[round(p.z - (z if z is not None else 0))] += 1
        for c in list(v.children_recursive): bpy.data.objects.remove(c)
        bpy.data.objects.remove(v); apag += 1
print(f"vasos em telhado/laje apagados: {apag} (alturas acima do chão: {sorted(alt.items())[:8]}); restam no chão: {sum(1 for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith('Vaso_'))}")
bpy.ops.wm.save_mainfile(); print("salvo")
