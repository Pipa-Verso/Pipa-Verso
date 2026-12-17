# conta vértices da pele das mãos DENTRO dos objetos (paridade de raio em 3 direções; só conta se as 3 concordam)
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
P = globals(); PREF = P.get("PREF", ["rabiola_"]); FR = P.get("FR", [0, 30])
G = bpy.data.objects["Genies"]; pb = G.pose.bones; sc = bpy.context.scene
objs = [o for o in bpy.data.objects if o.type in ('MESH', 'CURVE') and any(o.name == p or o.name.startswith(p) for p in PREF)]
corpo = [o for o in bpy.data.objects if o.type == 'MESH' and any(m.type == 'ARMATURE' and m.object == G for m in o.modifiers) and o.visible_get()]
def dentro(bvh, p):
    r = []
    for d in (Vector((1, 0.013, 0.007)).normalized(), Vector((-0.011, 1, 0.017)).normalized(), Vector((0.009, -0.014, 1)).normalized()):
        n = 0; q = p.copy()
        for _ in range(60):
            h = bvh.ray_cast(q, d)
            if h[0] is None: break
            n += 1; q = h[0] + d * 1e-6
        r.append(n % 2 == 1)
    return all(r)
for fr in FR:
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        me = o.evaluated_get(dg).to_mesh(); W = o.matrix_world
        bvh = BVHTree.FromPolygons([W @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons]); o.evaluated_get(dg).to_mesh_clear()
        for ob in corpo:
            me2 = ob.evaluated_get(dg).to_mesh(); W2 = ob.matrix_world; n = 0; prof = 0
            for v in me2.vertices:
                p = W2 @ v.co
                if min((p - G.matrix_world @ pb[l + "Hand"].head).length for l in ("Left", "Right")) > 0.14: continue
                if dentro(bvh, p):
                    n += 1; h = bvh.find_nearest(p); prof = max(prof, (p - h[0]).length)
            ob.evaluated_get(dg).to_mesh_clear()
            if n: print("q", fr, o.name, "×", ob.name, n, "vértices dentro, prof. máx", round(prof * 1000, 1), "mm")
print("fim conferência", PREF)
