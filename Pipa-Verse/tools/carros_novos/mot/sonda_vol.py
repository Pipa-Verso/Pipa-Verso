import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
v = bpy.data.objects["Chevette_Volante"]
vs = [v.matrix_world @ p.co - O for p in v.data.vertices]
print("caixa volante", [round(min(p[i] for p in vs), 3) for i in range(3)], [round(max(p[i] for p in vs), 3) for i in range(3)], len(vs), "vért")
bv = BVHTree.FromObject(v, bpy.context.evaluated_depsgraph_get())
for p in ((0.223, -0.203, 0.668), (0.389, -0.277, 0.586), (0.526, -0.314, 0.874)):
    loc, nor, i, d = bv.find_nearest(O + Vector(p))
    print(p, "-> mais perto", tuple(round(x, 3) for x in loc - O), "dist %.3f" % d, "normal", tuple(round(x, 2) for x in nor), "lado", round((O + Vector(p) - loc).dot(nor), 3))
# malha fechada? arestas com 1 face
import bmesh
bm = bmesh.new(); bm.from_mesh(v.data); print("arestas de borda:", sum(1 for e in bm.edges if len(e.link_faces) == 1), "de", len(bm.edges)); bm.free()
