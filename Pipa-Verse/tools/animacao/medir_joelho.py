# Folga entre a pele dos JOELHOS e a capa (malha final, com liso e espessura), em todos os quadros 80-319.
# Mostra a menor distância e em quantos quadros algum ponto do joelho fica a menos de 2 mm do pano (ou atravessa).
import bpy
from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; CORPO = bpy.data.objects["Default"]; ob = bpy.data.objects["Toalha"]
GRP = {g.index: g.name for g in CORPO.vertex_groups}
sc.frame_set(80)
J = [G.matrix_world @ G.pose.bones[b].head for b in ("LeftLeg", "RightLeg")]
dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh()
JOELHO = [i for i, v in enumerate(me.vertices) if min(((CORPO.matrix_world @ v.co) - j).length for j in J) < 0.07]
CORPO.evaluated_get(dg).to_mesh_clear()
pior = 9.0; ruins = 0
for fr in range(80, 320, 2):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    mt = ob.evaluated_get(dg).to_mesh(); arv = BVHTree.FromPolygons([ob.matrix_world @ v.co for v in mt.vertices], [tuple(p.vertices) for p in mt.polygons]); ob.evaluated_get(dg).to_mesh_clear()
    mc = CORPO.evaluated_get(dg).to_mesh(); vs = [CORPO.matrix_world @ mc.vertices[i].co for i in JOELHO]; CORPO.evaluated_get(dg).to_mesh_clear()
    m = min(arv.find_nearest(v)[3] for v in vs)
    pior = min(pior, m); ruins += m < 0.002
print("joelho: %d vértices | menor folga até o pano %.1f mm | quadros com folga < 2 mm: %d de 120" % (len(JOELHO), pior * 1000, ruins))
sc.frame_set(80)
